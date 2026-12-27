namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

/// <summary>
/// What building and Visual Studio leave in a run folder, about 250 MB for each run. It can be built again, so a run
/// deletes it at its end. What the programs and tests recorded there is evidence and stays.
/// </summary>
internal static class BuildOutput
{
    private static readonly string[] Folders = ["bin", "obj", ".vs"];
    private static readonly string[] EvidencePrefixes = ["oracle-", "gate-"];
    private static readonly string[] EvidenceExtensions =
        [".jsonl", ".log", ".testlog", ".trx", ".dmp", ".coverage", ".binlog"];

    /// <summary>Returns the files that could not be deleted, such as those a program still uses.</summary>
    public static string[] Delete(string root)
    {
        var left = new List<string>();

        foreach (var folder in FindFolders(root).ToArray())
        {
            DeleteFolder(folder, left);
        }

        return [.. left];
    }

    private static bool IsEvidence(string file)
    {
        var name = Path.GetFileName(file);

        return EvidencePrefixes.Any(prefix => name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            || EvidenceExtensions.Contains(Path.GetExtension(name), StringComparer.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> FindFolders(string root) => Subfolders(root).SelectMany(folder =>
        Folders.Contains(Path.GetFileName(folder), StringComparer.OrdinalIgnoreCase)
            ? [folder]
            : FindFolders(folder));

    /// <summary>Links are left out: what they lead to may not belong to the run.</summary>
    private static string[] Subfolders(string folder) =>
        Directory.GetDirectories(
            folder,
            "*",
            new EnumerationOptions { AttributesToSkip = FileAttributes.ReparsePoint, IgnoreInaccessible = true });

    private static void DeleteFolder(string folder, List<string> left)
    {
        try
        {
            foreach (var subfolder in Subfolders(folder))
            {
                DeleteFolder(subfolder, left);
            }

            foreach (var file in Directory.GetFiles(folder).Where(file => !IsEvidence(file)))
            {
                DeleteFile(file, left);
            }

            if (!Directory.EnumerateFileSystemEntries(folder).Any())
            {
                Directory.Delete(folder);
            }
        }
        catch (DirectoryNotFoundException)
        {
            // Visual Studio may delete its own folders meanwhile.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            left.Add(folder);
        }
    }

    private static void DeleteFile(string file, List<string> left)
    {
        try
        {
            File.SetAttributes(file, FileAttributes.Normal);
            File.Delete(file);
        }
        catch (Exception exception) when (exception is FileNotFoundException or DirectoryNotFoundException)
        {
            // Already gone.
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            left.Add(file);
        }
    }
}
