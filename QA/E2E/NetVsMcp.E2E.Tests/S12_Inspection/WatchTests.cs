using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Watch expressions.</summary>
public sealed class WatchTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Watch values refresh on the next stop.</summary>
    [QaCase("S12-004", "Watches", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_start debug_stop debug_wait_for_break startup_project_set watch_add watch_list "
            + "watch_remove")]
    public Task Watches() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["name"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at debugLine in Main (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new WatchAdd("counter * 2", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "added with value",
            check: ["ok", "$ == \"0\""]);

        await test.Call(
            new WatchList(expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "contains the watch",
            check: ["ok", "[\"counter * 2\"] == \"0\""]);

        await test.Call(
            new WatchRemove("counter * 2"),
            expect: "removed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
