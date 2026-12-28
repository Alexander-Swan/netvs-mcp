using System.Diagnostics;
using NetVsMcp.Broker.Core.ToolServices.Projects;
using Xunit;

namespace NetVsMcp.Broker.Tests.ToolServices.Projects;

public class GitContextParseTests
{
    [Fact]
    public void ParseStatus_ReadsTheBranchAndRepositoryRelativePaths()
    {
        var (branch, files) = ProjectsToolService.ParseStatus(
            "## master...origin/master [ahead 2]\0 M src/App/Program.cs\0?? QA/notes.txt\0R  src/new.cs\0old.cs\0");
        Assert.Equal("master", branch);
        Assert.Equal(new[] { "src/App/Program.cs", "QA/notes.txt", "src/new.cs" }, files);
    }

    [Theory]
    [InlineData("## HEAD (no branch)\0", null)]
    [InlineData("## No commits yet on main\0", "main")]
    [InlineData("## feature/x\0", "feature/x")]
    public void ParseStatus_ReportsDetachedAndUnbornBranches(string output, string? expected) =>
        Assert.Equal(expected, ProjectsToolService.ParseStatus(output).Branch);

    [Fact]
    public void ParseStatus_KeepsNamesVerbatim() =>
        Assert.Equal(
            new[] { "QA Проект/a b.cs", "a -> b.txt", "tail .txt", "back\\slash.txt" },
            ProjectsToolService.ParseStatus("## main\0?? QA Проект/a b.cs\0?? a -> b.txt\0?? tail .txt\0?? back\\slash.txt\0").Files);

    [Fact]
    public async Task ReadGitContext_ReportsRealGitNamesRelativeToTheRepositoryRoot()
    {
        var root = Path.Combine(Path.GetTempPath(), "netvs-git-" + Guid.NewGuid().ToString("N"));
        var nested = Path.Combine(root, "src");
        Directory.CreateDirectory(nested);
        try
        {
            if (!Git(root, "init -q -b main"))
                return;  // git is not installed on this machine
            Git(root, "config user.email qa@example.invalid");
            Git(root, "config user.name QA");
            File.WriteAllText(Path.Combine(nested, "old.cs"), "class A {}");
            File.WriteAllText(Path.Combine(root, "outside.txt"), "x");
            Git(root, "add -A");
            Git(root, "commit -q -m init");
            Git(root, "mv src/old.cs src/renamed.cs");
            File.WriteAllText(Path.Combine(nested, "Проект ü.cs"), "x");
            File.WriteAllText(Path.Combine(nested, "it's #1 (ü).txt"), "x");
            File.WriteAllText(Path.Combine(root, "outside.txt"), "changed");

            var result = await ProjectsToolService.ReadGitContextAsync(nested, 100, CancellationToken.None);

            Assert.True(result.Supported, result.Message);
            Assert.NotNull(result.RootPath);
            Assert.Equal("main", result.Branch);
            Assert.Equal(Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar), Path.GetFullPath(result.RootPath!).TrimEnd(Path.DirectorySeparatorChar), ignoreCase: true);
            Assert.Equal(
                new[] { "src/it's #1 (ü).txt", "src/renamed.cs", "src/Проект ü.cs" },
                result.ChangedFiles.OrderBy(f => f, StringComparer.Ordinal).ToArray());
            Assert.All(result.ChangedFiles, f => Assert.True(File.Exists(Path.Combine(result.RootPath!, f)), f));
            Assert.False(result.Truncated);

            var limited = await ProjectsToolService.ReadGitContextAsync(nested, 1, CancellationToken.None);
            Assert.Single(limited.ChangedFiles);
            Assert.True(limited.Truncated);
        }
        finally
        {
            foreach (var file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                File.SetAttributes(file, FileAttributes.Normal);
            Directory.Delete(root, recursive: true);
        }
    }

    private static bool Git(string folder, string arguments)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo("git", "-C \"" + folder + "\" " + arguments)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true
            })!;
            process.WaitForExit(15000);
            return process.ExitCode == 0;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
