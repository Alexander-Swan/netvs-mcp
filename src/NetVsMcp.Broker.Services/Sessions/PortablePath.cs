using System.IO;

namespace NetVsMcp.Broker.Services;

internal static class PortablePath
{
    public static string GetRelativePath(string root, string path)
    {
#if NET472
        var directory = Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
        var target = Path.GetFullPath(path);
        if (!string.Equals(Path.GetPathRoot(directory), Path.GetPathRoot(target), StringComparison.OrdinalIgnoreCase)) return target;
        var sourceParts = directory.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
        var targetParts = target.Split(new[] { '\\', '/' }, StringSplitOptions.RemoveEmptyEntries);
        var common = 0;
        while (common < sourceParts.Length && common < targetParts.Length &&
            string.Equals(sourceParts[common], targetParts[common], StringComparison.OrdinalIgnoreCase)) common++;
        var parts = Enumerable.Repeat("..", sourceParts.Length - common).Concat(targetParts.Skip(common));
        var relative = string.Join(Path.DirectorySeparatorChar.ToString(), parts);
        if (relative.Length == 0) return ".";
        return target.EndsWith(Path.DirectorySeparatorChar) || target.EndsWith(Path.AltDirectorySeparatorChar)
            ? relative + Path.DirectorySeparatorChar : relative;
#else
        return Path.GetRelativePath(root, path);
#endif
    }
}
