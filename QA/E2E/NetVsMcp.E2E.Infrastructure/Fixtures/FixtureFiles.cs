using System.Security.Cryptography;

namespace NetVsMcp.E2E.Infrastructure.Fixtures;

/// <summary>
/// The run's own copy of the fixture solutions, and an untouched baseline next to it. Everything counts as fixture
/// input
/// except build output, IDE state and the files the fixture programs write while they run.
/// </summary>
internal sealed class FixtureFiles(string runRoot)
{
    private static readonly string[] SkippedFolders = ["bin", "obj", ".vs", "x64", "TestResults"];
    private static readonly string[] ProjectFiles =
        [".csproj", ".vbproj", ".fsproj", ".vcxproj", ".slnx", ".sln", ".props", ".targets"];

    public const string PathsSolution = "QA Проект 漢字/QaPaths.slnx";

    public string Root { get; } = Path.Combine(runRoot, "fixtures");

    public string Baseline { get; } = Path.Combine(runRoot, "fixtures-baseline");

    public string MainSolution => PathOf("QaFull.slnx");

    public string PathOf(string relative) => relative.Contains("${")
        ? throw new StepFailedException($"The placeholder in the path '{relative}' was not resolved.")
        : Path.GetFullPath(Path.Combine(Root, relative));

    /// <summary>
    /// A case may have cleaned the solution, so a program that is started outside Visual Studio is built again if it is
    /// gone.
    /// </summary>
    public async Task BuildIfMissingAsync(string project, string program)
    {
        if (File.Exists(PathOf(program)) || !File.Exists(PathOf(project)))
        {
            return;
        }

        var build = await ProcessRunner.RunAsync(
            "dotnet",
            ["build", PathOf(project), "-nologo", "-v", "q"],
            Root,
            TimeSpan.FromMinutes(5));

        if (build.ExitCode != 0)
        {
            throw new BlockedException($"{project} did not build: {build.Output}");
        }

        await File.AppendAllLinesAsync(
            Path.Combine(runRoot, "rebuilt-programs.log"),
            [$"{DateTime.UtcNow:O} {program} was missing and was built again"]);
    }

    public static bool IsInput(string root, string path)
    {
        var name = Path.GetFileName(path);

        return !Path.GetRelativePath(root, path).Split(Path.DirectorySeparatorChar).SkipLast(1).Any(
            SkippedFolders.Contains)
            && !name.StartsWith("oracle-", StringComparison.OrdinalIgnoreCase)
            && !name.StartsWith("gate-", StringComparison.OrdinalIgnoreCase)
            && !name.EndsWith(".user", StringComparison.OrdinalIgnoreCase)
            && !name.EndsWith(".suo", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>SHA-256 of every fixture input by relative path.</summary>
    public static SortedDictionary<string, string> Hashes(string root)
    {
        var hashes = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        // Visual Studio may delete build folders during the walk; a vanished input still shows up as missing.
        var options =
            new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = 0 };

        foreach (var path in Directory.EnumerateFiles(root, "*", options).Where(file => IsInput(root, file)))
        {
            hashes[Path.GetRelativePath(root, path).Replace('\\', '/')] = Hash(path);
        }

        return hashes;
    }

    public SortedDictionary<string, string> Hashes() => Hashes(Root);

    public static string Hash(string path)
    {
        using var stream = SharedFile.Open(path);

        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    public void Prepare(string source, int copies = 3)
    {
        if (Directory.Exists(Root))
        {
            throw new InvalidOperationException($"{Root} already exists; a run never reuses a fixture copy.");
        }

        Copy(source, Root);
        WriteDataFiles(PathOf("QaConsole/Data"));
        WriteDuplicateSolutions(copies);
        Copy(Root, Baseline);
    }

    /// <summary>Files that differ from the baseline, and files only the run copy has.</summary>
    public (string[] Changed, string[] Added) Differences()
    {
        var current = Hashes(Root);
        var baseline = Hashes(Baseline);

        return ([.. baseline
            .Where(pair => current.GetValueOrDefault(pair.Key) != pair.Value)
            .Select(pair => pair.Key)],
            [.. current.Keys.Where(key => !baseline.ContainsKey(key))]);
    }

    public string? DescribeDifferences()
    {
        var (changed, added) = Differences();

        return changed.Length + added.Length == 0
            ? null
            : $"changed: {string.Join(", ", changed)}; added: {string.Join(", ", added)}";
    }

    /// <summary>
    /// Puts every input back to its baseline bytes. Returns the restored files; throws when a difference remains.
    /// </summary>
    public string[] Restore(out bool projectChanged)
    {
        var (changed, added) = Differences();

        foreach (var file in changed)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathOf(file))!);
            File.Copy(Path.Combine(Baseline, file), PathOf(file), overwrite: true);
            // A fresh time stamp, so that MSBuild does not take the restored file for up to date.
            File.SetLastWriteTimeUtc(PathOf(file), DateTime.UtcNow);
        }

        foreach (var file in added)
        {
            File.Delete(PathOf(file));
        }

        string[] all = [.. changed, .. added];

        projectChanged =
            all.Any(path => ProjectFiles.Contains(Path.GetExtension(path), StringComparer.OrdinalIgnoreCase));

        return DescribeDifferences() is { } left
            ? throw new IOException("The fixture could not be restored: " + left)
            : all;
    }

    private static void Copy(string source, string target)
    {
        foreach (var path in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories).Where(file =>
            IsInput(source, file)))
        {
            var destination = Path.Combine(target, Path.GetRelativePath(source, path));
            Directory.CreateDirectory(Path.GetDirectoryName(destination)!);
            File.Copy(path, destination);
        }
    }

    private static void WriteDataFiles(string folder)
    {
        Directory.CreateDirectory(folder);

        File.WriteAllText(
            Path.Combine(folder, "CrlfBom.txt"),
            "first line\r\nsecond line\r\nthird line Ж 日本\r\n",
            new UTF8Encoding(true));

        File.WriteAllText(Path.Combine(folder, "LfNoBom.txt"), "first line\nsecond line\nthird line Ж 日本\n");

        File.WriteAllText(
            Path.Combine(folder, "Large.txt"),
            string.Concat(Enumerable.Range(1, 20_000).Select(number => $"line {number:D5} of 20000\n")));
    }

    /// <summary>
    /// Copies of QaConsole.slnx for routing cases. The first two share a solution name in different folders.
    /// </summary>
    private void WriteDuplicateSolutions(int count)
    {
        var copies = new List<object>();

        for (var number = 1; number <= count; number++)
        {
            var folder = PathOf(number <= 2 ? $"multi/dup/{(number == 1 ? "a" : "b")}" : $"multi/copy{number}");

            foreach (var project in new[] { "QaConsole", "QaHelper" })
            {
                Copy(PathOf(project), Path.Combine(folder, project));
            }

            foreach (var file in new[]
            {
                "QaConsole.slnx",
                "Directory.Build.props",
                "Directory.Build.targets",
                "Directory.Packages.props"
            })
            {
                File.Copy(PathOf(file), Path.Combine(folder, file));
            }

            File.WriteAllText(Path.Combine(folder, "QaConsole", "Marker.txt"), $"qa-multi-marker-{number}\r\n");

            copies.Add(
                new
                {
                    solutionPath = Path.Combine(folder, "QaConsole.slnx"),
                    markerFile = "QaConsole/Marker.txt",
                    marker = $"qa-multi-marker-{number}"
                });
        }

        File.WriteAllText(
            PathOf("multi/multi.json"),
            Json.Write(new { copies, duplicateName = "QaConsole" }, indented: true));
    }
}
