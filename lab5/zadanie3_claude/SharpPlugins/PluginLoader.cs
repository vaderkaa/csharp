using System.Reflection;
using System.Runtime.Loader;

namespace SharpPlugins;

public static class PluginLoader
{
    public static LoadedPack Load(string path)
    {
        // LADOWANIE ZE SCIEZKI DO WLASNEGO, ZWALNIALNEGO AssemblyLoadContext
        var context = new AssemblyLoadContext(name: null, isCollectible: true);
        Assembly assembly = context.LoadFromAssemblyPath(Path.GetFullPath(path)); // laduje mi do context i zwraca uchwyt do Assembly

        PluginPackAttribute? pluginPackAttribute = assembly.GetCustomAttribute<PluginPackAttribute>();
        if(pluginPackAttribute is null)
        {
            context.Unload();
            throw new InvalidOperationException($"Assembly '{assembly.GetName().Name}' does not have [PluginPack] attribute.");
            // assembly.GetName().Name - wyciaga nazwe paczki
            // assembly.GetName().Version - wyciaga wersje
        }

        string author = pluginPackAttribute.Author;
        string? website = pluginPackAttribute.Website;

        Console.WriteLine($"Autor: {author}");
        Console.WriteLine($"Strona: {website ?? "brak"}");

        // Zakładamy na start, że nie ma readme (zwrócimy null, jeśli nic nie znajdziemy)
        string? readme = null;

        // Pobieramy nazwy wszystkich plików (zasobów) osadzonych wewnątrz pliku .dll
        string[] resourceNames = assembly.GetManifestResourceNames();

        // Przechodzimy po każdej nazwie zasobu z tej listy
        foreach (string resourceName in resourceNames)
        {
            // Sprawdzamy, czy nazwa kończy się na "readme.txt" (bez względu na wielkość liter)
            if (resourceName.EndsWith("readme.txt", StringComparison.OrdinalIgnoreCase))
            {
                // Otwieramy strumień (dostęp do bajtów pliku) dla znalezionego zasobu; "using" zamknie go po zakończeniu bloku
                using Stream? stream = assembly.GetManifestResourceStream(resourceName);

                // Upewniamy się, że strumień rzeczywiście udało się otworzyć
                if (stream is not null)
                {
                    // Tworzymy czytnik tekstu ze strumienia; "using" zwolni go po zakończeniu bloku
                    using var reader = new StreamReader(stream);

                    // Czytamy całą zawartość pliku jako string i zapisujemy do zmiennej readme
                    readme = reader.ReadToEnd();
                }

                // Przerywamy pętlę, bo znaleźliśmy już nasz readme.txt i nie musimy szukać dalej
                break;
            }
        }

        IReadOnlyList<PluginInfo> plugins = PluginInspector.FindPlugins(assembly);

        return new LoadedPack(context, assembly, author, website, readme, plugins);
    }
}
