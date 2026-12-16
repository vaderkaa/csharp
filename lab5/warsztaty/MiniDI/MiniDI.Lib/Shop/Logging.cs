using MiniDI.Lib;

namespace MiniDI.Lib.Shop;

public interface ILogger
{
    int Id { get; }
    void Log(string message);
}

[Service(typeof(ILogger), Singleton = true)]
public class ConsoleLogger : ILogger
{
    private static int _created;

    public int Id { get; } = Interlocked.Increment(ref _created);

    public void Log(string message) => Console.WriteLine($"[log #{Id}] {message}");
}
