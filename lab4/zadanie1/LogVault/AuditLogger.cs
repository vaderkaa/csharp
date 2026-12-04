namespace LogVault;

public class AuditLogger : IDisposable
{
    private readonly VaultEngine _engine;
    private readonly StreamWriter _writer;
    private bool _disposed;

    public AuditLogger(VaultEngine engine, Stream outputStream)
    {
        _engine = engine;
        _writer = new StreamWriter(outputStream, leaveOpen: true);
        throw new NotImplementedException();
    }

    public void Dispose()
    {
        throw new NotImplementedException();
    }
}