namespace NetVsMcp.E2E.Infrastructure.Tests.VisualStudio;

/// <summary>A run deletes what can be built again, and nothing that was recorded.</summary>
public sealed class BuildOutputTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("netvs-e2e-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private string Write(string relative)
    {
        var path = Path.Combine(_folder, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "x");

        return Path.GetFullPath(path);
    }

    private string[] Files() =>
    [
        .. Directory.EnumerateFiles(_folder, "*", SearchOption.AllDirectories)
            .Select(file => Path.GetRelativePath(_folder, file).Replace('\\', '/'))
            .Order(StringComparer.Ordinal)
    ];

    [Fact]
    public void OnlyBuildOutputIsDeleted()
    {
        string[] kept =
        [
            "case-ledger.jsonl",
            "fixtures/.vs/QaFull.slnx/v18/TestStore/0/000.testlog",
            "fixtures/QaConsole/Program.cs",
            "fixtures/QaPaths/bin/Debug/oracle-paths.jsonl",
            "logs/S13-005.txt",
        ];

        foreach (var file in kept)
        {
            Write(file);
        }

        Write("drivers/Router/bin/Router/release/Router.dll");
        Write("fixtures/.vs/QaFull.slnx/v18/.suo");
        Write("fixtures/QaPaths/bin/Debug/QaPaths.dll");
        File.SetAttributes(Write("fixtures/QaConsole/obj/project.assets.json"), FileAttributes.ReadOnly);

        Assert.Empty(BuildOutput.Delete(_folder));

        Assert.Equal(kept, Files());
        Assert.False(Directory.Exists(Path.Combine(_folder, "fixtures/QaConsole/obj")));
    }

    [Fact]
    public void AFileInUseIsReportedAndTheRestIsDeleted()
    {
        var used = Write("fixtures/QaConsole/bin/used.dll");
        Write("fixtures/QaConsole/bin/other.dll");

        using (new FileStream(used, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Assert.Equal([used], BuildOutput.Delete(_folder));
        }

        Assert.Equal(["fixtures/QaConsole/bin/used.dll"], Files());
    }

    [Fact]
    public void ALinkIsNotFollowed()
    {
        var outside = Directory.CreateTempSubdirectory("netvs-e2e-outside-");

        try
        {
            var file = Path.Combine(Directory.CreateDirectory(Path.Combine(outside.FullName, "bin")).FullName, "a.dll");
            File.WriteAllText(file, "x");
            var link = Path.Combine(_folder, "link");
            Assert.Equal(0, ProcessRunner.Run("cmd", ["/c", "mklink", "/J", link, outside.FullName]).ExitCode);

            BuildOutput.Delete(_folder);

            Assert.True(File.Exists(file));
            Directory.Delete(link);
        }
        finally
        {
            outside.Delete(recursive: true);
        }
    }
}
