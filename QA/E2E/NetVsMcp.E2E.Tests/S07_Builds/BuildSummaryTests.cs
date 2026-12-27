using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>A build reports its own result, not an earlier one.</summary>
public sealed class BuildSummaryTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>The read right after a waited build contains the full summary of that build.</summary>
    /// <remarks>Verified by: Summary line and timestamp.</remarks>
    [QaCase("S07-001", "Waited solution build returns its own summary", Priority.P0, Fixture.Console,
        Tools = "build_solution output_clear output_read", VerifiedBy = typeof(FreshBuildCheck))]
    public Task WaitedSolutionBuildReturnsItsOwnSummary() => Run(async test =>
    {
        await test.Call(
            new OutputClear("Build"),
            check: ["ok", "$ == true"]);

        await test.Call(
            new BuildSolution(waitForBuildToFinish: true),
            expect: "completed with errors=0",
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new OutputRead("Build"),
            expect: "contains this build's ========== summary",
            check: ["ok", @"text =~ ========== Build: \d+ succeeded, 0 failed", "text =~ Build started at"]);
    });

    /// <summary>Unchanged earlier output never satisfies the wait.</summary>
    [QaCase("S07-002", "Build with an earlier summary still in the pane", Priority.P0, Fixture.Console,
        Tools = "build_project build_solution output_read")]
    public Task BuildWithAnEarlierSummaryStillInThePane() => Run(async test =>
    {
        await test.Call(
            new BuildSolution(waitForBuildToFinish: true),
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new BuildProject("${fx.consoleProject}", waitForBuildToFinish: true),
            expect: "completed",
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new OutputRead("Build"),
            expect: "this build's own summary only: VS clears the Build pane when a build starts, so the earlier "
                + "summary is gone",
            check:
            [
                "ok",
                "text =~ ^Build started at",
                "text =~ ========== Build: .*==========",
                "text !~ Project: QaBlazorAuto"
            ]);
    });

    /// <summary>The read after each waited build contains that build's summary.</summary>
    /// <remarks>Verified by: Timestamps in the summaries.</remarks>
    [QaCase("REG-006", "Waited build returns its own summary", Priority.P0, Fixture.Console,
        Tools = "build_project build_solution output_read", VerifiedBy = typeof(OwnBuildSummariesCheck), Suite = "S07")]
    public Task WaitedBuildReturnsItsOwnSummary() => Run(async test =>
    {
        await test.Call(
            new BuildSolution(waitForBuildToFinish: true),
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new BuildProject("${fx.consoleProject}", waitForBuildToFinish: true),
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new OutputRead("Build"),
            expect: "second summary present",
            check: ["ok", "text =~ ^Build started at", "text =~ ========== Build: .*=========="]);
    });
}
