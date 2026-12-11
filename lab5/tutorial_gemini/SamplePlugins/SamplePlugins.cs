using PluginContracts;

namespace SamplePlugins;

public class DbConfig
{
    public string Host { get; set; } = "localhost";
    public int Port { get; set; }
}

public class ExporterConfig
{
    public string OutputFormat { get; set; } = "json";
    public double Threshold { get; set; }
    public DbConfig Database { get; set; } = new();
}

[Plugin("DataExporter", priority: 1)]
public class DataExporterPlugin
{
    [Config]
    public ExporterConfig Settings { get; set; } = new();

    [OnInit]
    public void Prepare()
    {
        Console.WriteLine($"[Init] Łączenie z {Settings.Database.Host}:{Settings.Database.Port}");
    }

    [OnRun]
    public void Execute()
    {
        Console.WriteLine($"[Run] Eksport do {Settings.OutputFormat}, próg={Settings.Threshold}");
    }
}

[Plugin("BrokenPlugin", priority: 0)]
public class BrokenPlugin
{
    // Brak konstruktora bezparametrowego -> powinien zostać pominięty z ostrzeżeniem!
    // DLACZEGO? bo ta klasa jest oznaczona jako plugin, wiec MUSI miec konstruktor bezparametrowy
    public BrokenPlugin(int x) { }
}