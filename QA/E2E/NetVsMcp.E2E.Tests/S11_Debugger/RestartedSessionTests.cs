using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>A restarted session accepts Hot Reload.</summary>
public sealed class RestartedSessionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Hot Reload works after restart and changes the running program.</summary>
    /// <remarks>Verified by: QaConsole independent record of the restarted PID.</remarks>
    [QaCase("REG-020", "Restarted session accepts Hot Reload", Priority.P0, Fixture.Console,
        Tools = "breakpoint_group_remove breakpoint_set debug_continue debug_hot_reload_apply debug_restart "
            + "debug_start debug_wait_for_break editor_replace startup_project_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S11")]
    public Task RestartedSessionAcceptsHotReload() => Run(async test =>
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
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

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
            capture: ["generation"]);

        await test.Call(
            new DebugRestart(),
            expect: "restarted; generation increases",
            check: ["ok", "..generation > ${generation}"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the new process stopped at debugLine (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new EditorReplace(
                "${fx.program}",
                "${fx.editLine}",
                startColumn: 1,
                "${fx.editLine}",
                endColumn: 1,
                "            hot = 2;\n"),
            expect: "inserted after `hot = 1;`",
            check: ["ok"]);

        await test.Call(
            new DebugHotReloadApply(),
            expect: "applied; not 'initialization was not confirmed' (the restarted session has a baseline)",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "the case's point removed; other points untouched",
            check: ["ok", "$ == 1"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Step(
            "wait for the `end` record in ${fx.consoleOracle}; the restarted process's `visit` records after the "
                + "first have hot = 2",
            () => test.Records.RanChangedCode("${fx.consoleOracle}", lastProcessOnly: true));
    });
}
