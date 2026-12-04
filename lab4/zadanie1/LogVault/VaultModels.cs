using System.ComponentModel;

namespace LogVault;

public enum ChangeKind
{
    Unchanged,
    New,
    Modified,
    Deleted
}

public sealed record LogFileInfo(string RelativePath, string FullPath, long Size, DateTime LastWriteTime);
public sealed record IndexEntry(string Path, long Size, string Hash);
public sealed record FileChange(string Path, ChangeKind Kind);

public sealed class BatchReport(IReadOnlyList<FileChange> changes, string? bundlePath)
{
    public IReadOnlyList<FileChange> Changes { get; } = changes;
    public string? BundlePath { get; } = bundlePath;

    public int New => Changes.Count(c => c.Kind == ChangeKind.New);
    public int Modified => Changes.Count(c => c.Kind == ChangeKind.Modified);
    public int Deleted => Changes.Count(c => c.Kind == ChangeKind.Deleted);
    public int Unchanged => Changes.Count(c => c.Kind == ChangeKind.Unchanged);
}

public class FileDiscoveredEventArgs(LogFileInfo file) : CancelEventArgs
{
    public LogFileInfo File { get; } = file;
}

public class FileArchivedEventArgs(LogFileInfo file, ChangeKind kind) : EventArgs
{
    public LogFileInfo File { get; } = file;
    public ChangeKind Kind { get; } = kind;
}

public class BatchCompletedEventArgs(BatchReport report) : EventArgs
{
    public BatchReport Report { get; } = report;
}