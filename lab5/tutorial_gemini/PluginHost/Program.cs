using System.Reflection;
using PluginContracts; // PluginHost musi go znac w momencie kompilacji, wiec musi byc referencja ORAZ using
using PluginHost;

string dllPath = args.Length > 0
    ? args[0] // args[0] to juz 1 element tablicy string args[0], ktora kompilator tworzy w tle, a nie nazwa programu
    : Path.GetFullPath(@"..\SamplePlugins\bin\Debug\net10.0\SamplePlugins.dll"); // zaklada, ze uruchamiam program z PluginHost

if (!File.Exists(dllPath))
{
    Console.WriteLine($"[ERROR] Nie znaleziono pliku: {dllPath}");
    return;
}

var loadContext = new PluginLoadContext(); // przestrzen do zarzadzania zaladowanymi zestawami

try
{
    Assembly pluginAssembly = loadContext.LoadFromAssemblyPath(dllPath); // metoda dziedziczona z AssemblyLoadContext
    // otwiera plik binarny .dll, laduje jej zawartosc i rejestruje zestaw, zeby klasy mogly byc uzywane w czasie wykonania programu
    // pluginAssembly.GetName() — zwraca dane z manifestu zestawu (nazwę i wersję)
    // pluginAssembly.GetExportedTypes() — zwraca tablicę Type[]
    // ze wszystkimi publicznymi klasami zdefiniowanymi w tym pliku .dll (DataExporterPlugin, BrokenPlugin, DbConfig, ExporterConfig)
    // pluginAssembly.GetCustomAttributes(...) — zwraca atrybuty przypisane do całego zestawu

    AssemblyName assemblyName = pluginAssembly.GetName();
    Console.WriteLine($"Załadowano zestaw: {assemblyName.Name}, wersja: {assemblyName.Version}");

    var validPlugins = new List<(Type PluginType, PluginAttribute Attribute)>();

    foreach (Type type in pluginAssembly.GetExportedTypes()) // zwraca wszystkie publiczne typy zdefiniowane w .dll
    // System.Type opisuje definicje typu (nazwe, konstruktory, wlasciwosci, metody, atrybuty - customowe i wbudowane)
    {
        if (!type.IsClass || type.IsAbstract) // odrzuca typy, ktore nie sa klasami i klasy abstrakcyjne
            continue;

        PluginAttribute? pluginAttr = type.GetCustomAttribute<PluginAttribute>(); // metoda rozszerzajaca z System.Reflection, przeszukuje metadane klasy
        if (pluginAttr is null) // jesli null to znaczy, ze sprawdzana klasa to zwykla klasa pomocnicza
            continue;

        if (type.GetConstructor(Type.EmptyTypes) is null) // Type.EmptyTypes to Type[0], czyli pusta tablica typow
        // szukamy konstruktora bezparametrowego
        // jesli konstruktor jest private lub nie ma konstruktora BEZPARAMETROWEGO, to zwraca null
        {
            Console.WriteLine($"[WARN] Pomijam wtyczkę '{pluginAttr.Name}' ({type.Name}) — brak publicznego konstruktora bezparametrowego.");
            continue;
        }

        validPlugins.Add((type, pluginAttr));
    }

    // sortowanie wtyczek rosnaco po priority
    var sortedPlugins = validPlugins
        .OrderBy(p => p.Attribute.Priority)
        .ThenBy(p => p.Attribute.Name, StringComparer.Ordinal)
        .ToList();

    Console.WriteLine($"Znaleziono poprawnych wtyczek: {sortedPlugins.Count}");
    foreach (var (pluginType, attr) in sortedPlugins)
    {
        Console.WriteLine($" - {attr.Name} (priorytet: {attr.Priority}, klasa: {pluginType.Name})"); // name to wbudowana wlasciwosc klasy System.Type
    }

    // przykladowe dane konfiguracyjne przekazywane do wtyczek
    var configData = new Dictionary<string, string>
    {
        ["OutputPath"] = "C:\\export",
        ["MaxRetries"] = "3",
        ["Database.Host"] = "localhost",
        ["Database.Port"] = "5432"
    };

    // etap 4: wykonywanie wtyczek
    MethodInfo genericBindDefinition = typeof(ConfigBinder).GetMethod(nameof(ConfigBinder.Bind), BindingFlags.Public | BindingFlags.Static)!;

    foreach (var (pluginType, attr) in sortedPlugins)
    {
        Console.WriteLine($"\n[INFO] Uruchamiam wtyczkę '{attr.Name}'...");

        try
        {
            // 1. tworzy instancje wtyczki
            object pluginInstance = Activator.CreateInstance(pluginType)!;
            // znajdz w klasie pluginType bezparametrowy konstruktor i go wywolaj

            // 2. szuka wlasciwosci z atrybutem [Config], wypelnia ja przez ConfigBinder i przypisuje
            foreach (PropertyInfo prop in pluginType.GetProperties(BindingFlags.Public | BindingFlags.Instance))
            {
                ConfigAttribute? configAttr = prop.GetCustomAttribute<ConfigAttribute>();
                if (configAttr is not null && prop.CanWrite)
                {
                    // wywolujemy ConfigBinder.Bind<PropType>(configData, "")
                    MethodInfo bindMethod = genericBindDefinition.MakeGenericMethod(prop.PropertyType);
                    object? boundConfig = bindMethod.Invoke(null, new object[] { configData, "" });

                    prop.SetValue(pluginInstance, boundConfig);
                }
            }

            // 3. wywoluje wszystkie metody oznaczone [OnInit], a nastepnie [OnRun]
            MethodInfo[] methods = pluginType.GetMethods(BindingFlags.Public | BindingFlags.Instance);

            foreach (MethodInfo method in methods.Where(m => m.GetCustomAttribute<OnInitAttribute>() is not null))
            {
                method.Invoke(pluginInstance, null);
            }

            foreach (MethodInfo method in methods.Where(m => m.GetCustomAttribute<OnRunAttribute>() is not null))
            {
                method.Invoke(pluginInstance, null);
            }

            Console.WriteLine($"[OK] Wtyczka '{attr.Name}' zakończyła pracę pomyślnie.");
        }
        catch (TargetInvocationException ex)
        {
            // 4a. odpakowujemy prawdziwy wyjatek rzucony wewnatrz metody wywolanej przez Invoke()
            Exception realException = ex.InnerException ?? ex;
            Console.WriteLine($"[FAIL] Błąd wtyczki '{attr.Name}': {realException.Message}");
        }
        catch (Exception ex)
        {
            // 4b. inne bledy (np. ConfigBindingException przy parsowaniu konfiguracji)
            Console.WriteLine($"[FAIL] Błąd wtyczki '{attr.Name}': {ex.Message}");
        }
    }
}
finally
{
    loadContext.Unload(); // unloaduje pliki .dll i pozwala GarbageCollector usunac sam loadContext
}