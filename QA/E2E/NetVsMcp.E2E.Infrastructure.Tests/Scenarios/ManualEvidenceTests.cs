namespace NetVsMcp.E2E.Infrastructure.Tests.Scenarios;

/// <summary>A manual case passes only with complete evidence for exactly this case, procedure and build.</summary>
public sealed class ManualEvidenceTests : OfflineRun
{
    private static readonly string[] Items = ["1. Look at it.", "2. Look again."];

    private string Folder => Run.Evidence.PathOf("manual");

    /// <summary>Complete evidence, and one way to spoil it.</summary>
    private Task<string?> JudgeAsync(Action<Dictionary<string, object?>>? change = null, string? receipt = null)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, "a.png"), "picture");
        File.WriteAllText(Run.Evidence.PathOf("outside.png"), "picture");

        var evidence = Json.Arguments(new
        {
            caseId = "S22-008", vsixSha256 = Run.Candidate.VsixSha256, checks = Items.Select(item =>
                new { expected = item, observed = "It is there.", passed = true, artifacts = new[] { "a.png" } }),
        });

        change?.Invoke(evidence);
        File.WriteAllText(Path.Combine(Folder, "S22-008.json"), Json.Write(evidence));

        File.WriteAllText(
            Path.Combine(Folder, "cleanup.json"),
            receipt ?? """{"fixture":"clean","debugMode":"\"dbgDesignMode\"","points":"[]","pendingEdits":"[]"}""");

        return RunAsync(Folder);
    }

    private Task<string?> RunAsync(string? folder) => RunCaseAsync(test =>
    {
        ManualEvidence.Require(new ContractSteps(test), folder, Items);

        return Task.CompletedTask;
    }, id: "S22-008");

    private static Dictionary<string, object?> First(Dictionary<string, object?> evidence) =>
        (Dictionary<string, object?>)evidence.Items("checks")[0]!;

    [Fact]
    public async Task CompleteEvidencePassesAndIsRecordedWithItsHashes()
    {
        Assert.Null(await JudgeAsync());
        Assert.Equal(CaseStatus.Passed, Ledger[0].GetString("status"));
        var row = Assert.Single(RecordFile.Read(Run.Evidence.PathOf("manual-evidence.jsonl")));

        Assert.Equal(
            FixtureFiles.Hash(Path.Combine(Folder, "a.png")),
            row.Items("items")[0].Items("artifacts")[0].GetString("sha256"));
    }

    [Fact]
    public async Task WithoutEvidenceTheCaseIsBlocked()
    {
        Assert.Contains(RunSettings.ManualEvidenceVariable, await RunAsync(null));
        Assert.Contains("does not exist", await RunAsync(Folder));
        Assert.All(Ledger, record => Assert.Equal(CaseStatus.Blocked, record.GetString("status")));
    }

    [Fact]
    public async Task IncompleteOrForeignEvidenceIsNotAccepted()
    {
        Action<Dictionary<string, object?>>[] changes =
        [
            entry => entry["caseId"] = "S19-004",
            entry => entry["vsixSha256"] = "0",
            entry => entry["checks"] = new List<object?> { First(entry) },
            entry => First(entry)["expected"] = "1. Look at something else.",
            entry => First(entry)["observed"] = "",
            entry => First(entry)["passed"] = "true",
            entry => First(entry)["artifacts"] = new List<object?>(),
            entry => First(entry)["artifacts"] = new List<object?> { "missing.png" },
            entry => First(entry)["artifacts"] = new List<object?> { @"..\outside.png" },
        ];

        foreach (var change in changes)
        {
            Assert.Contains("not accepted", await JudgeAsync(change));
        }

        Assert.Contains("clean fixture", await JudgeAsync(receipt: """{"fixture":"dirty"}"""));
        Assert.All(Ledger, record => Assert.Equal(CaseStatus.Blocked, record.GetString("status")));
    }

    [Fact]
    public async Task AFailedObservationFailsTheCase()
    {
        Assert.Contains("judged as failed", await JudgeAsync(entry => First(entry)["passed"] = false));
        Assert.Equal(CaseStatus.Failed, Ledger[0].GetString("status"));
    }
}
