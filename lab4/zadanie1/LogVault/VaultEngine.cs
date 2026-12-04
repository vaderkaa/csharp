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

    public event EventHandler<FileDiscoveredEventArgs>? FileDiscovered;
    public event EventHandler<FileArchivedEventArgs>? FileArchived;
    public event EventHandler<BatchCompletedEventArgs>? BatchCompleted;
    public event EventHandler? EmptyRun;

    protected virtual void OnFileDiscovered(FileDiscoveredEventArgs e) => FileDiscovered?.Invoke(this, e);
    protected virtual void OnFileArchived(FileArchivedEventArgs e) => FileArchived?.Invoke(this, e);
    protected virtual void OnBatchCompleted(BatchCompletedEventArgs e) => BatchCompleted?.Invoke(this, e);
    protected virtual void OnEmptyRun() => EmptyRun?.Invoke(this, EventArgs.Empty);

    public BatchReport Run()
    {
        throw new NotImplementedException();
    }
}