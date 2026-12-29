using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S22_Router;

/// <summary>Router handoff and updates in the main solution.</summary>
public sealed class RouterTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>No wrong routing, lost state, hangs or growth beyond budgets.</summary>
    /// <remarks>Verified by: Analyze-Reliability.ps1 output.</remarks>
    [QaCase("S22-005", "Analytics buffer: drain, retry, full-buffer rejection",
        Priority.P1, Fixture.Multi, Area = "data",
        MainSolution = true)]
    public Task AnalyticsBufferDrainRetryFullBufferRejection() => Contract(async test =>
    {
        await UnitTests.Passed(
            test,
            UnitTests.Broker,
            "BufferedAnalyticsTests",
            "FailedBatchRemainsAvailableForRetryWithoutDuplication",
            "CapacityIsBoundedAndAcceptedRecordsArePreserved",
            "ReadingSavesAllAcceptedRecords",
            "ShutdownDoesNotWaitForTheDisk",
            "RecordingDoesNotWaitForAnInProgressDiskCommit");

        // The driver records 15,000 calls from eight threads after a first one, and exits.
        var driver = await UnitTests.BuildAsync(test.Run, "QA/harness/drivers/NetVsMcp.Analytics.Qa");
        var output = test.Run.Evidence.PathOf($"analytics-{DateTime.UtcNow:HHmmssfff}");

        var result = await ProcessRunner.RunAsync(
            Path.Combine(driver, "NetVsMcp.Analytics.Qa.exe"),
            [output, "delete", "15000"]);

        test.Check(result.ExitCode == 0, $"The analytics driver ended with {result.ExitCode}: {result.Output}");
        var stored = AnalyticsDatabase.CountCalls(Path.Combine(output, "analytics.db"));
        test.Check(stored == 15_001, $"{stored} calls are in the database after shutdown.");
    });

    /// <summary>No wrong routing, lost state, hangs or growth beyond budgets.</summary>
    /// <remarks>Verified by: Analyze-Reliability.ps1 output.</remarks>
    [QaCase("S22-002", "Quit/kill old or successor master at 0-500 ms", Priority.P1, Fixture.Multi,
        MainSolution = true, SlowBecause = "It starts 14 Visual Studio instances and ends 10 around handoffs.")]
    public Task QuitKillOldOrSuccessorMasterAt0500Ms() =>
        Contract(async test =>
            await new RouterCampaign(test, await RouterCampaign.FunctionalTargetAsync(test.Run))
                .CloseAroundAHandoff());

    /// <summary>No wrong routing, lost state, hangs or growth beyond budgets.</summary>
    /// <remarks>Verified by: Analyze-Reliability.ps1 output.</remarks>
    [QaCase("S22-004", "Four-hour soak, 5 instances, 6 readers", Priority.P1, Fixture.Multi,
        Area = "performance", MainSolution = true)]
    public Task FourHourSoak5Instances6Readers() => Contract(async test =>
    {
        var target = await RouterCampaign.ReleaseTargetAsync(test.Run);
        await new RouterCampaign(test, target).Soak();
    });

    /// <summary>Every numbered assertion holds and original settings/ownership are restored.</summary>
    /// <remarks>
    /// Verified by: Recorded listener/PID identities, UI screenshots, settings before/after, logs and cleanup receipt.
    /// </remarks>
    [QaCase("S22-008", "Isolated legacy upgrade cleanup preserves unrelated configuration", Priority.P1, Fixture.Multi,
        MainSolution = true, SlowBecause = "It builds and runs unit tests and starts another Visual Studio.")]
    public Task IsolatedLegacyUpgradeCleanupPreservesUnrelatedConfiguration() => Contract(async test =>
    {
        await new LegacyBrokerSteps(test).CleanUpDuringAStart();

        // The rest needs a separate Windows account with the historical installation, so a person carries it out.
        if (Environment.GetEnvironmentVariable(RunSettings.ManualEvidenceVariable) is { Length: > 0 })
        {
            ManualEvidence.Require(test, LegacyUpgrade);
        }
        else
        {
            test.NotCovered(LegacyBrokerSteps.NotAutomated);
        }
    });

    /// <summary>The procedure of S22-008. Recorded evidence has to repeat each text exactly.</summary>
    internal static readonly string[] LegacyUpgrade =
    [
        "1. In an isolated test environment, create the historical per-user Run entry and start a matching-channel "
            + "legacy broker.",
        "2. Load the new extension. Verify startup removal and broker exit precede router startup.",
        "3. Verify another user's process, an opposite-channel broker, and unrelated Run entries are preserved.",
        "4. Verify missing historical Release startup targets are removed and repeated cleanup is harmless.",
        "Automated migration tests use a controlled fake broker process to check identity/channel filtering and "
            + "shutdown without altering installed client configuration.",
    ];
}
