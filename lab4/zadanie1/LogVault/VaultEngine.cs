using System.IO.Abstractions;

namespace LogVault;

public class VaultEngine(
    IFileSystem fs,
    string sourceDirectory,
    string repositoryDirectory,
    IReadOnlyList<string> ignorePatterns)
{
    public string SourceDirectory { get; } = fs.Path.GetFullPath(sourceDirectory);
    public string RepositoryDirectory { get; } = fs.Path.GetFullPath(repositoryDirectory);

    // listy subskrybentow
    public event EventHandler<FileDiscoveredEventArgs>? FileDiscovered;
    public event EventHandler<FileArchivedEventArgs>? FileArchived;
    public event EventHandler<BatchCompletedEventArgs>? BatchCompleted;
    public event EventHandler? EmptyRun;

    // przyciski
    protected virtual void OnFileDiscovered(FileDiscoveredEventArgs e) => FileDiscovered?.Invoke(this, e);
    protected virtual void OnFileArchived(FileArchivedEventArgs e) => FileArchived?.Invoke(this, e);
    protected virtual void OnBatchCompleted(BatchCompletedEventArgs e) => BatchCompleted?.Invoke(this, e);
    protected virtual void OnEmptyRun() => EmptyRun?.Invoke(this, EventArgs.Empty);

    // SPRAWDZA CO ZMIENILO SIE OD OSTATNIEGO BACKUPU, PAKUJE TYLKO ZMIENIONE PLIKI DO NOWEGO ZIPA I ZAPISUJE INDEX WSZYSTKICH AKTUALNYCH PLIKOW
    public BatchReport Run()
    {
        if (PathHelper.IsInside(fs, repositoryDirectory, sourceDirectory))
            throw new InvalidOperationException();

        // skanowanie katalogu zrodlowego i posortowanie po RelativePath
        var scanner = new LogScanner(fs, sourceDirectory, ignorePatterns);
        var discoveredFiles = scanner.Scan().OrderBy(x => x.RelativePath, StringComparer.Ordinal).ToList();

        // wczytanie indeksu z najnowszej paczki, o ile istnieje
        var archiver = new VaultArchiver(fs);
        string? latestBundle = archiver.ListBundles(RepositoryDirectory).LastOrDefault();
        VaultIndex previousIndex = latestBundle is not null
        ? archiver.ReadIndex(latestBundle)
        : new VaultIndex();

        var newIndex = new VaultIndex();
        var filesToStore = new List<LogFileInfo>();
        var changes = new List<FileChange>(); // lub odpowiedni model zmian w raporcie

        foreach (var discoveredFile in discoveredFiles)
        {
            var discoveredFileArgs = new FileDiscoveredEventArgs(discoveredFile);
            OnFileDiscovered(discoveredFileArgs);
            if (discoveredFileArgs.Cancel == true) // jesli chociaz jeden subskrybent odmowi przetwarzania pliku
                continue;

            // dla kazdego pliku oblicza skrot
            string hash;
            using (Stream stream = fs.File.OpenRead(discoveredFile.FullPath))
            {
                hash = StreamHelper.ComputeSha256(stream);
            }

            // dodanie do indeksu i klasyfikacja
            var entry = new IndexEntry(discoveredFile.RelativePath, discoveredFile.Size, hash);
            ChangeKind kind = previousIndex.Classify(entry);

            // robi to nawet jak jest Unchaged, bo index musi zawierac liste wszystkich plikow
            newIndex.Add(entry);
            changes.Add(new FileChange(discoveredFile.RelativePath, kind));

            OnFileArchived(new FileArchivedEventArgs(discoveredFile, kind));

            if (kind is ChangeKind.New or ChangeKind.Modified)
                filesToStore.Add(discoveredFile);
        }

        // WYKRYWANIE USUNIETYCH PLIKOW
        foreach (var oldEntry in previousIndex.Entries)
        {
            if (!newIndex.Contains(oldEntry.Path))
                changes.Add(new FileChange(oldEntry.Path, ChangeKind.Deleted));
        }

        bool hasChanges = changes.Any(c => c.Kind != ChangeKind.Unchanged);

        // JESLI WYSTAPILA ZMIANA TO TWORZY NOWE REPO
        string? bundlePath = null;
        if (hasChanges)
        {
            bundlePath = archiver.CreateBundle(RepositoryDirectory, newIndex, filesToStore);
        }
        else
        {
            OnEmptyRun();
        }

        var report = new BatchReport(changes, bundlePath);
        OnBatchCompleted(new BatchCompletedEventArgs(report));

        return report;
    }
}