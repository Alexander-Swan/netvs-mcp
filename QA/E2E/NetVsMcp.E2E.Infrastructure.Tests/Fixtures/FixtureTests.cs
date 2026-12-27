namespace NetVsMcp.E2E.Infrastructure.Tests.Fixtures;

public sealed class FixtureTests : OfflineRun
{
    private string Program => Run.Files.PathOf("QaConsole/Program.cs");

    [Fact]
    public void ChangedAddedAndDeletedFilesAreRestored()
    {
        var original = File.ReadAllBytes(Program);

        Assert.Null(Run.Files.DescribeDifferences());
        File.AppendAllText(Program, "// changed");
        File.WriteAllText(Run.Files.PathOf("QaConsole/New.cs"), "");
        File.Delete(Run.Files.PathOf("QaConsole/QaConsole.csproj"));
        // What a program or Visual Studio writes is not a difference.
        File.WriteAllText(Run.Files.PathOf("QaConsole/oracle-console.jsonl"), "{}");
        Directory.CreateDirectory(Run.Files.PathOf("QaConsole/obj"));
        File.WriteAllText(Run.Files.PathOf("QaConsole/obj/x.cs"), "");

        var restored = Run.Files.Restore(out var projectChanged);

        Assert.Equal(
            ["QaConsole/New.cs", "QaConsole/Program.cs", "QaConsole/QaConsole.csproj"],
            restored.Order(StringComparer.Ordinal));

        Assert.True(projectChanged);
        Assert.Equal(original, File.ReadAllBytes(Program));
        Assert.Null(Run.Files.DescribeDifferences());
        Assert.True(File.Exists(Run.Files.PathOf("QaConsole/oracle-console.jsonl")));
    }

    [Fact]
    public void ALockedFileCannotBeCertified()
    {
        File.AppendAllText(Program, "// changed");
        using var held = new FileStream(Program, FileMode.Open, FileAccess.Read, FileShare.Read);

        Assert.ThrowsAny<IOException>(() => Run.Files.Restore(out _));
    }

    [Fact]
    public void MarkersGiveLinesAndColumns()
    {
        var lines = File.ReadAllLines(Program);

        int Number(string name) => (int)(long)Run.Bindings.Find("FX-CONSOLE", name)!;
        Assert.Contains("qa-throw", lines[Number("throwLine") - 1]);
        Assert.StartsWith("Double(", lines[Number("callLine") - 1][(Number("callColumn") - 1)..]);
        Run.Bindings.Runtime["throwLine"] = 7L;
        Assert.Equal(7, Number("throwLine"));
    }

    [Fact]
    public void OnlyRecordsOfTheLastStartCount()
    {
        // The last line is still being written.
        var records = RecordFile.Parse(
            [
                """{"kind":"start","pid":1}""",
                """{"kind":"visit","i":0}""",
                """{"kind":"start","pid":2}""",
                """{"kind":"visit","i":1}""",
                """{"kind":"vis"""
            ]);

        Assert.Equal([1L], records.LastRun().OfKind("visit").Values("i"));
        Assert.Equal([0L], records.LastRun(1).OfKind("visit").Values("i"));
        Assert.Empty(records.LastRun(3));
    }
}
