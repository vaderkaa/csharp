using System.IO.Abstractions;
using System.IO.Enumeration;

namespace LogVault;

public class LogScanner(IFileSystem fs, string rootDirectory, IReadOnlyList<string> ignorePatterns)
{
    public string RootDirectory { get; } = fs.Path.GetFullPath(rootDirectory);

    public bool IsIgnored(string relativePath)
    {
        string path = PathHelper.NormalizePath(fs, relativePath);
        string[] segments = path.Split('/');
        // POTRZEBUJEMY DWOCH PETLI
        foreach(var segment in segments)
            foreach(var pattern in ignorePatterns)
                if (FileSystemName.MatchesSimpleExpression(pattern, segment, true)) // pattern, segment, ignoreCase
                    return true;

        return false;
    }

    public IEnumerable<LogFileInfo> Scan()
    {
        var dirInfo = fs.DirectoryInfo.New(RootDirectory);
        if (!dirInfo.Exists)
            yield break;

        foreach (var fileInfo in dirInfo.EnumerateFiles("*", 
        new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true }))
        {
            string relativePath = PathHelper.NormalizePath(fs, fs.Path.GetRelativePath(RootDirectory, fileInfo.FullName));  // uwaga na kolejnosc!!!
            if (!IsIgnored(relativePath))
            {
                var logFileInfo = new LogFileInfo(relativePath, fileInfo.FullName,
                fileInfo.Length, fileInfo.LastWriteTimeUtc);
                yield return logFileInfo;
            }
        }
    }

    public int CountMatching(string suffix) // liczba nieignorowanych plikow w drzewie, ktore koncza sie na suffix
    {
        int result = 0;

        var files = Scan();
        foreach(var file in files)
        {
            if (file.FullPath.EndsWith(suffix, StringComparison.Ordinal))
                result++;
        }

        return result;
    }
}