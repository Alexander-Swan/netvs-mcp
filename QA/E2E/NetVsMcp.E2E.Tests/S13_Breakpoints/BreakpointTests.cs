using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S13_Breakpoints;

/// <summary>Setting, finding, disabling and removing breakpoints.</summary>
public sealed class BreakpointTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>List reflects every change; a disabled breakpoint never stops.</summary>
    [DependsOnLanguage]
    [QaCase("S13-001", "Set, list, disable, enable, remove", Priority.P0, Fixture.Console,
        Tools = "breakpoint_enable breakpoint_list breakpoint_remove breakpoint_set debug_continue debug_start "
            + "debug_stop startup_project_set")]
    public Task SetListDisableEnableRemove() => Run(async test =>
    {
        const string AtPoint = "location =~ ^${fx.program}:${fx.debugLine}:";
        const string AtNextLine = "location =~ ^${fx.program}:${fx.debugLine2}:";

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
            new BreakpointList(),
            expect: "contains name and group",
            check: ["ok", """$ has {"name":"${name}","groupName":"${case.group}"}"""]);

        await test.Call(
            new BreakpointEnable(enabled: false, "${name}"),
            expect: "disabled",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BreakpointList(),
            expect: "the breakpoint is listed as disabled",
            check: ["ok", "$.[?name=${name}].enabled == false"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine2}", groupName: "${case.group}-next"),
            expect: "a second breakpoint on the next line, where the program stops if the first does not hold it",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "the first stop is on the next line: the disabled breakpoint did not stop",
            check: ["ok", "..outcome == stopped", "..frames.[0].location =~ ^${fx.program}:${fx.debugLine2}:"]);

        await test.Call(
            new BreakpointEnable(enabled: true, "${name}"),
            expect: "enabled",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BreakpointList(),
            expect: "the breakpoint is listed and no longer disabled",
            check: ["ok", """$ has {"name":"${name}"}""", "$.[?name=${name}].enabled != false"]);

        await test.Call(
            new DebugContinue(),
            expect: "the enabled breakpoint stops the next iteration",
            check: ["ok", "outcome == stopped", AtPoint]);

        await test.Call(
            new BreakpointRemove("${name}"),
            expect: "removed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BreakpointList(),
            expect: "only the second breakpoint is left",
            check: ["ok", "#$ == 1", "$.all*.name != ${name}"]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped on the next line of this iteration",
            check: ["ok", "outcome == stopped", AtNextLine]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped on the next line of the following iteration: the removed breakpoint did not stop",
            check: ["ok", "outcome == stopped", AtNextLine]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>No orphan breakpoint after a failure.</summary>
    [QaCase("S13-005", "Invalid locations and paths", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set tracepoint_set")]
    public Task InvalidLocationsAndPaths() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.program}", line: 999999, groupName: "${case.group}"),
            expect: "request error naming the location",
            check: ["err", "$text ~ 999999"]);

        await test.Call(
            new BreakpointSet("Missing.cs", line: 1, groupName: "${case.group}"),
            expect: "request error",
            check: ["err", "$text ~ Missing.cs"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.debugLine}", "x", "Z:/no/such/dir/t.jsonl", "${case.group}"),
            expect: "filePath not usable",
            check: ["err", "$text ~ filePath"]);
    });

    /// <summary>
    /// Disabling with continueExecution resumes the program; enabling restores the point without an implicit execution
    /// command.
    /// </summary>
    [QaCase("S13-007", "Disable with continueExecution and settle", Priority.P1, Fixture.Console,
        Tools = "breakpoint_enable breakpoint_list breakpoint_set debug_start debug_status debug_stop "
            + "debug_wait_for_break startup_project_set")]
    public Task DisableWithContinueExecutionAndSettle() => Run(async test =>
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
            new BreakpointSet("${fx.program}", "${fx.debugLine2}", groupName: "${case.group}-sentinel"),
            expect: "a separate owned sentinel immediately after debugLine; it makes the resumed stop deterministic",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointEnable(enabled: false, "${name}", continueExecution: true, settleTimeoutMilliseconds: 2000),
            expect: "disabled; continuation is requested while disabling (the documented contract); the response "
                + "reports the observed resume outcome",
            check: ["ok"]);

        await test.Call(
            new BreakpointList(),
            expect: "the breakpoint is listed as disabled, the sentinel is not",
            check:
            [
                "ok",
                "$.[?name=${name}].enabled == false",
                "$.[?groupName=${case.group}-sentinel].enabled != false"
            ]);

        await test.Call(
            new DebugStatus(),
            expect: "paused at debugLine2 in iteration i = 0 with a stopId different from the setup's: the sentinel "
                + "proves execution advanced",
            check: ["ok", "mode == dbgBreakMode", "stopId != ${stopId}"],
            capture: ["resumedStopId=stopId"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 10),
            expect: "the pause is at debugLine2",
            check: ["ok", "..frames.[0].location =~ ^${fx.program}:${fx.debugLine2}:"]);

        await test.Call(
            new DebugEvaluate("i"),
            expect: "still the first iteration",
            check: ["ok", """expression.["i"] == 0"""]);

        await test.Call(
            new BreakpointEnable(enabled: true, "${name}"),
            expect: "enabled without requesting another resume",
            check: ["ok", "$ == true"]);

        await test.Call(
            new BreakpointList(),
            expect: "the case's point is enabled again; unrelated points are unchanged",
            check: ["ok", """$ has {"name":"${name}","groupName":"${case.group}"}""", """$text !~ "enabled":false"""]);

        await test.Call(
            new DebugStatus(),
            expect: "still at the sentinel pause with the same post-resume stopId: enabling did not resume again",
            check: ["ok", "mode == dbgBreakMode", "stopId == ${resumedStopId}"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Errors are request errors with guidance; no orphan breakpoint.</summary>
    /// <remarks>Verified by: breakpoint_list.</remarks>
    [QaCase("REG-015", "breakpoint_set request errors", Priority.P0, Fixture.Console,
        Tools = "breakpoint_set tracepoint_set", VerifiedBy = typeof(NoPointsLeftCheck), Suite = "S13")]
    public Task BreakpointSetRequestErrors() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.program}", line: 999999, groupName: "${case.group}"),
            expect: "request error",
            check: ["err", "$text ~ 999999"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.debugLine}", "x", "Z:/no/such/dir/t.jsonl", "${case.group}"),
            expect: "request error",
            check: ["err", "$text ~ filePath"]);
    });
}
