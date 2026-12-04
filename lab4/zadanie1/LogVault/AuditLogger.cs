namespace LogVault;

public class AuditLogger : IDisposable
{
    private readonly VaultEngine _engine;
    private readonly StreamWriter _writer;
    private bool _disposed;

    public AuditLogger(VaultEngine engine, Stream outputStream)
    {
        _engine = engine;
        _writer = new StreamWriter(outputStream, leaveOpen: true); // zeby nie zamknac outputStream z zewnatrz przy zamykaniu _writer

        // subskrybuje zdarzenia silnika
        _engine.FileArchived += OnFileArchived;
        _engine.BatchCompleted += OnBatchCompleted;
        _engine.EmptyRun += OnEmptyRun;
    }

    // dla plikow innych niz Unchaged wypisuje linijke
    private void OnFileArchived(object? sender, FileArchivedEventArgs e)
    {
        if (_disposed)
            return;

        if (e.Kind == ChangeKind.Unchanged)
            return;

        _writer.WriteLine($"[{e.Kind}] {e.File.RelativePath}");
    }

    // wypisuje cos przy EmptyRun
    private void OnEmptyRun(object? sender, EventArgs e)
    {
        if (_disposed)
            return;

        _writer.WriteLine("[Empty] No changes detected.");
    }

    private void OnBatchCompleted(object? sender, BatchCompletedEventArgs e)
    {
        if (_disposed)
            return;

        var report = e.Report;
        _writer.WriteLine($"[Summary] +{report.New} ~{report.Modified} -{report.Deleted} ={report.Unchanged}");
        _writer.Flush();
    }

    // TU TRZEBA ODPIAC SUBSKRYBCJE!!!
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;

        _engine.FileArchived -= OnFileArchived;
        _engine.BatchCompleted -= OnBatchCompleted;
        _engine.EmptyRun -= OnEmptyRun;

        _writer.Dispose();
    }
}