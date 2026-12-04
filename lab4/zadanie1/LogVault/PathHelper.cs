using System.IO.Abstractions;

namespace LogVault;

public static class PathHelper
{
    public static string NormalizePath(IFileSystem fs, string path)
    {
        string normalized = path.Replace(fs.Path.DirectorySeparatorChar, '/');
        return normalized;
    }

    public static bool IsInside(IFileSystem fs, string path, string directory)
    {
        string fullPath = fs.Path.GetFullPath(path);
        string fullDirectory = fs.Path.GetFullPath(directory);

        string relative = NormalizePath(fs, fs.Path.GetRelativePath(fullDirectory, fullPath)); // z directory do path
        if (relative == ".." || relative.StartsWith("../") || fs.Path.IsPathRooted(relative))
            return false;

        return true;
    }
}