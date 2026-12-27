using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Changing code while it runs.</summary>
public sealed class HotReloadTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Program shows the new behavior without restart.</summary>
    /// <remarks>Verified by: QaConsole independent record: hot = 2 after the apply.</remarks>
    [QaCase("S12-010", "Hot Reload apply", Priority.P0, Fixture.Console,
        Tools = "breakpoint_group_remove breakpoint_set debug_continue debug_hot_reload_apply debug_start "
            + "debug_wait_for_break editor_replace startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task HotReloadApply() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "stopped at debugLine (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId"]);

        await test.Call(
            new EditorReplace(
                "${fx.program}",
                "${fx.editLine}",
                startColumn: 1,
                "${fx.editLine}",
                endColumn: 1,
                "            hot = 2;\n"),
            expect: "inserted after `hot = 1;`, so it takes effect",
            check: ["ok"]);

        await test.Call(
            new DebugHotReloadApply(),
            expect: "applied",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "the case's point removed",
            check: ["ok", "$ == 1"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Step(
            "wait for the `end` record in ${fx.consoleOracle}; every `visit` record after the first has hot = 2",
            () => test.Records.RanChangedCode("${fx.consoleOracle}"));
    });
}
