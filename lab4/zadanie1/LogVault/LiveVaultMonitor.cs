using System.IO.Abstractions;

namespace LogVault;

// 'sealed' oznacza, ze zadna inna klasa nie moze po tej klasie dziedziczyc (wymog z polecenia)
public sealed class LiveVaultMonitor : IDisposable
{
    private readonly VaultEngine _engine;
    private readonly TimeSpan _quietPeriod;
    private readonly Func<string, bool> _isIgnored;

    // timer z przestrzeni System.Threading - uruchamia wskazana metode w tle po uplywie zadanego czasu
    private readonly Timer _timer;

    // obiekt z System.IO.Abstractions, ktory nasluchuje na zmiany w systemie plikow
    private readonly IFileSystemWatcher _watcher;

    // zwykly pusty obiekt uzywany jako "klodka" do synchronizacji watkow (lock)
    // zapobiega sytuacji, w ktorej dwa watki naraz grzebia w timerze albo w _disposed.
    private readonly object _lock = new();

    // flaga pilnujaca, czy obiekt zostal juz zamkniety przez Dispose()
    private bool _disposed;

    // zdarzenia, na ktore moga zapisac sie uzytkownicy monitora (np. UI, konsola albo testy):
    // 1. Odpala sie natychmiast po wykryciu nieignorowanej zmiany na dysku (przed odliczaniem timera)
    public event EventHandler<FileSystemEventArgs>? RawChangeDetected;
    // 2. Odpala sie dopiero wtedy, gdy zapadnie cisza (_quietPeriod) i silnik zakonczy automatyczny backup
    public event EventHandler<BatchCompletedEventArgs>? AutoBackupCompleted;

    public LiveVaultMonitor(
        IFileSystem fs,
        VaultEngine engine,
        TimeSpan quietPeriod,
        Func<string, bool> isIgnored)
    {
        _engine = engine;
        _quietPeriod = quietPeriod;
        _isIgnored = isIgnored;

        // TWORZENIE WSTRZYMANEGO TIMERA
        // - OnTimerElapsed: metoda, ktora ma sie wykonac, gdy czas minie
        // - null: brak dodatkowego obiektu stanu przekazywanego do metody
        // - Timeout.Infinite (dueTime): czas do pierwszego uruchomienia = NIESKONCZONOSC (czyli na razie nie tyka)
        // - Timeout.Infinite (period): odstep miedzy kolejnymi powtorzeniami = NIESKONCZONOSC (nie powtarzaj cyklicznie)
        _timer = new Timer(OnTimerElapsed, null, Timeout.Infinite, Timeout.Infinite);

        // TWORZENIE OBSERWATORA KATALOGU
        _watcher = fs.FileSystemWatcher.New(engine.SourceDirectory);

        // obserwuj nie tylko glowny folder, ale tez wszystkie podfoldery w srodku
        _watcher.IncludeSubdirectories = true;

        // flagi bitowe (operator '|') mowia systemowi, na jakie dokladnie zmiany ma reagowac
        // zmiana nazwy pliku, zmiana nazwy folderu, zmiana daty ostatniego zapisu lub zmiana rozmiaru pliku
        _watcher.NotifyFilter = NotifyFilters.FileName
                              | NotifyFilters.DirectoryName
                              | NotifyFilters.LastWrite
                              | NotifyFilters.Size;

        // PODPINANIE ZDARZEN OBSERWATORA
        // Created, Changed i Deleted przekazuja argumenty typu FileSystemEventArgs
        // Renamed przekazuje RenamedEventArgs, ale poniewaz RenamedEventArgs DZIEDZICZY po FileSystemEventArgs,
        // C# pozwala podpiac te sama metode OnFsChanged pod wszystkie cztery zdarzenia (to sie nazywa kontrawariancja)
        _watcher.Created += OnFsChanged;
        _watcher.Changed += OnFsChanged;
        _watcher.Deleted += OnFsChanged;
        _watcher.Renamed += OnFsChanged;

        // Error odpala sie, gdy system operacyjny zgubi czesc zdarzen (np. przy kopiowaniu 10 000 plikow na raz
        // przepelni sie wewnetrzny bufor systemu). Wtedy tez chcemy zrestartowac timer i zrobic skanowanie
        _watcher.Error += OnFsError;
    }

    // domyslnie FileSystemWatcher po utworzeniu jest wylaczony
    // dopiero ustawienie EnableRaisingEvents = true sprawia, ze zaczyna wysylac powiadomienia
    public void Start()
    {
        _watcher.EnableRaisingEvents = true;
    }

    // ta metoda wywoluje sie automatycznie w tle za kazdym razem, gdy zmieni sie cos w obserwowanym folderze
    private void OnFsChanged(object sender, FileSystemEventArgs e)
    {
        // e.Name to sciezka wzgledna pliku od katalogu glownego (np. "podfolder\\log.txt")
        // czasami system potrafi wyslac zdarzenie bez nazwy pliku - wtedy je ignorujemy
        if (e.Name is null)
            return;

        // zamieniamy ukosniki na standardowe '/' (normalizacja), zeby funkcja _isIgnored dzialala niezaleznie od systemu
        string normalizedName = e.Name.Replace('\\', '/');

        // sprawdzamy predykatem (delegatem Func<string, bool>), czy ten plik ma byc ignorowany (np. pliki .tmp)
        if (_isIgnored(normalizedName))
            return;

        // informujemy subskrybentow na zewnatrz: "wykryto surowa zmiane na dysku"
        RawChangeDetected?.Invoke(this, e);

        // DEBOUNCING (tlumienie drgan / grupowanie zmian)
        // gdy program zapisuje plik, system czesto wysyla 3-4 zdarzenia w ciagu 5 milisekund (utworzenie + zmiana rozmiaru + zmiana daty)
        // zamiast robic 4 backupy pod rzad, przy KAZDEJ zmianie przestawiamy budzik (_timer) od nowa na pelny okres _quietPeriod
        // backup ruszy dopiero wtedy, gdy przez caly czas _quietPeriod nie pojawi sie zadna nowa zmiana!
        lock (_lock)
        {
            // jesli w miedzyczasie ktos wywolal Dispose(), nie dotykamy juz timera (bo rzucilby ObjectDisposedException)
            if (_disposed)
                return;

            // Change(dueTime, period):
            // - dueTime = _quietPeriod -> zadzwon za tyle czasu od teraz (resetuje poprzednie odliczanie!)
            // - period = Timeout.InfiniteTimeSpan -> zadzwon tylko RAZ, nie powtarzaj w kolko
            _timer.Change(_quietPeriod, Timeout.InfiniteTimeSpan);
        }
    }

    // reakcja na blad bufora FileSystemWatcher
    private void OnFsError(object sender, ErrorEventArgs e)
    {
        lock (_lock)
        {
            if (_disposed)
                return;

            // resetujemy timer tak samo jak przy zwyklej zmianie, zeby po uspokojeniu sie dysku wykonac pelne skanowanie
            _timer.Change(_quietPeriod, Timeout.InfiniteTimeSpan);
        }
    }

    // ta metoda odpali sie na osobnym watku z puli watkow (ThreadPool), gdy minie _quietPeriod bez zadnych nowych zmian
    private void OnTimerElapsed(object? state)
    {
        // wchodzimy do sekcji krytycznej lock (_lock)
        // dzieki temu nikt nie wywola Dispose() w polowie wykonywania _engine.Run()
        // i zaden inny watek nie namiesza w tym samym momencie
        lock (_lock)
        {
            if (_disposed)
                return;

            try
            {
                // uruchamiamy pelny cykl backupu w silniku
                var report = _engine.Run();

                // powiadamiamy subskrybentow na zewnatrz, ze automatyczny backup zakonczyl sie sukcesem
                AutoBackupCompleted?.Invoke(this, new BatchCompletedEventArgs(report));
            }
            catch
            {
                // BARDZO WAZNE
                // OnTimerElapsed dziala na watku w tle (ThreadPool), a nie w glownej petli programu.
                // w .NET nieobsluzony wyjatek na watku w tle natychmiast zabija cala aplikacje (crash procesu).
                // pusty catch wylapuje ewentualny blad (np. plik chwilowo zablokowany przez inny proces) i chroni proces przed ubiciem.
            }
        }
    }

    public void Dispose()
    {
        // blokujemy dostep innym watkom na czas sprzatania
        lock (_lock)
        {
            if (_disposed)
                return;

            // ustawiamy flage na true na samym poczatku - dzieki temu jesli wlasnie w tle odpalilo sie
            // OnFsChanged albo OnTimerElapsed, to po wejsciu w lock od razu zobacza _disposed == true i wyjda
            _disposed = true;

            // najpierw wylaczamy nasluchiwanie nowych zdarzen z dysku
            _watcher.EnableRaisingEvents = false;

            // odpinamy wszystkie nasze metody od obserwatora (dobra praktyka przy IDisposable)
            _watcher.Created -= OnFsChanged;
            _watcher.Changed -= OnFsChanged;
            _watcher.Deleted -= OnFsChanged;
            _watcher.Renamed -= OnFsChanged;
            _watcher.Error -= OnFsError;

            // zwalniamy zasoby systemowe obserwatora oraz timera
            _watcher.Dispose();
            _timer.Dispose();
        }
    }
}