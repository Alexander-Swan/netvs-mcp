using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>Rebuild, clean and cancel.</summary>
public sealed class BuildControlTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Outputs removed by clean and recreated by rebuild.</summary>
    /// <remarks>Verified by: bin/obj timestamps.</remarks>
    [QaCase("S07-003", "Rebuild, clean and status", Priority.P1, Fixture.Console,
        Tools = "build_status clean_solution rebuild_solution", VerifiedBy = typeof(BuildArtifactsCheck))]
    public Task RebuildCleanAndStatus() => Run(async test =>
    {
        await test.Call(
            new RebuildSolution(waitForBuildToFinish: true),
            expect: "completed",
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new CleanSolution(),
            expect: "cleaned",
            check: ["ok", "outcome == completed", "lastBuildInfo == 0"]);

        await test.Call(
            new BuildStatus(),
            expect: "idle with last result",
            check: ["ok", "state == vsBuildStateDone", "outcome == completed"]);
    });

    /// <summary>Cancel stops only this session's build.</summary>
    [QaCase("S07-004", "Non-waited build and cancel", Priority.P1, Fixture.Full,
        Tools = "build_cancel build_solution build_status")]
    public Task NonWaitedBuildAndCancel() => Run(async test =>
    {
        await test.Call(
            new BuildSolution(waitForBuildToFinish: false),
            expect: "accepted",
            check: ["ok", "outcome == accepted"],
            capture: ["buildId"]);

        await test.Call(
            new BuildStatus(),
            expect: "running",
            check: ["ok", "buildId == ${buildId}", "state == vsBuildStateInProgress"]);

        await test.Call(
            new BuildCancel(),
            expect: "canceled",
            check: ["ok", "buildId == ${buildId}"]);

        await test.Call(
            new BuildStatus(),
            expect: "canceled/idle",
            check:
            [
                "ok",
                "buildId == ${buildId}",
                "state != vsBuildStateInProgress",
                """outcome in ["canceled","completed","failed"]""",
                "poll:30"
            ]);

        await test.Call(
            new BuildCancel(),
            expect: "nothing to cancel is reported as success",
            check: ["ok", "state != vsBuildStateInProgress"]);
    });
}
