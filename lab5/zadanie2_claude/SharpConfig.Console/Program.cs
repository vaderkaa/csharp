using System.Reflection;
using SharpConfig;

internal class Program
{
    private static void Main()
    {
        try
        {
            Assembly assembly = Assembly.GetExecutingAssembly();

            var name = assembly.GetName();
            var description = assembly.GetCustomAttribute<AssemblyDescriptionAttribute>()?.Description;

            Console.WriteLine($"Nazwa: {name.Name}");
            Console.WriteLine($"Wersja: {name.Version}");
            Console.WriteLine($"Opis: {description}");

            SharpConfigAssemblyValidator.Validate(assembly);
        }
        catch (AggregateException ex)
        {
            foreach (var innerEx in ex.InnerExceptions)
            {
                Console.WriteLine($"[{innerEx.GetType().Name}] {innerEx.Message}");
            }
        }

        // TODO: Etap 4 - wczytanie zasobu settings.ini
    }
}

// TODO: odkomentuj po wykonaniu etapu 1

public class ServerConfig : SharpConfigBase
{
    [Setting("server.host")]
    public string Host { get; set; } = "";

    [Setting("server.port", Help = "Port nasłuchiwania")]
    public int Port { get; set; }

    [Setting("server.timeout")]
    public double Timeout { get; set; }

    [Setting("server.verbose")]
    public bool Verbose { get; set; }

    [Rule(1, "Port must be in range 1-65535.")]
    public bool IsPortValid() => Port is > 0 and <= 65535;

    [Rule(2, "Timeout must be positive.")]
    public bool IsTimeoutValid() => Timeout > 0;
}

public class BrokenConfig : SharpConfigBase
{
    [Setting("items")]
    public List<int> Items { get; set; } = [];
}

public abstract class NamedConfig : SharpConfigBase
{
    [Setting("name")]
    public string Name { get; set; } = "";
}

public class BrokenRuleConfig : NamedConfig
{
    [Rule(1, "Name is required.")]
    public string HasName() => Name;
}
