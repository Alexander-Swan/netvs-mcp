namespace NetVsMcp.E2E.Infrastructure.Tests.Running;

/// <summary>What a run records, and what its report concludes from that.</summary>
public sealed class EvidenceTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("netvs-e2e-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void ARerunKeepsTheFirstFailureAndItsLog()
    {
        var evidence = new Evidence(_folder);
        var ledger = new CaseLedger(evidence);

        CaseResult Result(
            string id,
            string status,
            string log,
            string tool) => new(id, "a", "S", status, null, [], "clean", TimeSpan.Zero, log) { ProvenTools = [tool] };

        Assert.Equal(1, ledger.Record(Result("S-1", CaseStatus.Failed, "first", "a_tool")));
        Assert.Equal(2, ledger.Record(Result("S-1", CaseStatus.Passed, "second", "a_tool")));
        ledger.Record(Result("S-2", CaseStatus.Passed, "", "b_tool"));
        ledger.Record(Result("S-3", CaseStatus.Blocked, "", "c_tool"));
        Assert.Equal("first", File.ReadAllText(evidence.PathOf("logs/S-1.txt")));
        Assert.Equal("second", File.ReadAllText(evidence.PathOf("logs/S-1-attempt-2.txt")));

        // The report judges by the same ledger: only the case without any failed attempt proves its tools.
        var report = RunReport.Create(
            RecordFile.Read(evidence.PathOf(CaseLedger.FileName)),
            ["a_tool", "b_tool", "c_tool", "d_tool"]);

        Assert.Equal(
            (CaseStatus.Failed, CaseStatus.Passed, CaseStatus.Blocked),
            (report.Outcomes["S-1"], report.Outcomes["S-2"], report.Outcomes["S-3"]));

        Assert.Equal(["b_tool"], report.CoveredTools);
        Assert.Equal(["a_tool", "c_tool", "d_tool"], report.UncoveredTools);
        Assert.Contains("1 of 4", report.ToMarkdown());
    }

    [Fact]
    public void AnEmptyInventoryProvesNothing() => Assert.Contains("0 of 0", RunReport.Create([], []).ToMarkdown());

    [Fact]
    public void AnExistingLogIsNeverOverwritten()
    {
        var evidence = new Evidence(_folder);
        evidence.WriteNew("a.txt", "1");
        Assert.Throws<IOException>(() => evidence.WriteNew("a.txt", "2"));
    }

    /// <summary>Programs compare these paths with the ones Visual Studio reports (S22-003).</summary>
    [Fact]
    public void AnEvidencePathIsWrittenAsVisualStudioReportsIt()
    {
        var evidence = new Evidence(_folder);
        Assert.Equal(Path.Combine(evidence.Root, "router", "cycle-001"), evidence.PathOf("router/cycle-001"));
    }
}
