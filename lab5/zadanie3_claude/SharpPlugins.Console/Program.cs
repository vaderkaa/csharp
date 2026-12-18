using System.Reflection;
using SharpPlugins;

[assembly: PluginPack("Sharp Team", Website = "https://example.com")]

internal class Program
{
    private static void Main(string[] args)
    {
        Assembly assembly = Assembly.GetExecutingAssembly();

        Assembly currentAssembly = Assembly.GetExecutingAssembly();

        string appName = currentAssembly.GetName().Name ?? "unknown";
        string appVersion = currentAssembly.GetName().Version?.ToString() ?? "0.0.0.0";

        // opis z atrybutu [AssemblyDescription] (systemowy)
        string? appDescription = currentAssembly.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description;

        Console.WriteLine($"Assembly: {appName} v{appVersion}");
        if (!string.IsNullOrEmpty(appDescription))
        {
            Console.WriteLine($"Description: {appDescription}");
        }
        Console.WriteLine();

        string[] paths;
        if (args.Length > 0)
            paths = args;
        else
            paths = new string[] { currentAssembly.Location };

        foreach(string path in paths)
        {
            // na koncu wywola pack.Dispose() czyli context.Unload()
            using LoadedPack pack = PluginLoader.Load(path);

            Console.WriteLine($"=== Pack: {pack.Assembly.GetName().Name} ===");
            Console.WriteLine($"Author: {pack.Author}");
            Console.WriteLine($"Website: {pack.Website ?? "brak"}");

            if (pack.Readme is not null)
            {
                Console.WriteLine("--- Readme ---");
                Console.WriteLine(pack.Readme);
            }

            Console.WriteLine("--- Plugins ---");
            foreach (PluginInfo plugin in pack.Plugins)
            {
                Console.WriteLine($"  Plugin: {plugin.Name} (priority: {plugin.Priority})");
                if (plugin.Description is not null)
                {
                    Console.WriteLine($"    {plugin.Description}");
                }

                foreach (CommandInfo command in plugin.Commands)
                {
                    Console.WriteLine($"    - {command.Name}: {command.Help ?? "no help"}");
                }
            }

            Console.WriteLine();
        }
    }
}

[Plugin("calc", Priority = 5, Description = "Simple calculator")]
public class Calculator
{
    [Command("add", Help = "Adds two numbers.")]
    public int Add(int a, int b) => a + b;

    [Command("div")]
    public int Divide(int a, int b) => a / b;
}

[Plugin("text", Description = "Text utilities")]
public class TextTools
{
    [Command("upper", Help = "Converts text to upper case.")]
    public string Upper(string text) => text.ToUpperInvariant();
}
