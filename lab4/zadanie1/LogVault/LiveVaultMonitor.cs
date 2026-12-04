using System.IO.Abstractions;

namespace LogVault;

public sealed class LiveVaultMonitor : IDisposable
{
    private readonly VaultEngine _engine;
    private readonly TimeSpan _quietPeriod;
    private readonly Func<string, bool> _isIgnored;
    private readonly IFileSystemWatcher _watcher;
    private readonly Timer _timer;
    private readonly Lock _lock = new();
    private bool _disposed;

    public event EventHandler<FileSystemEventArgs>? RawChangeDetected;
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
        throw new NotImplementedException();
    }

    public void Start()
    {
        throw new NotImplementedException();
    }

    public void Dispose()
    {
        throw new NotImplementedException();
    }
}