using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Exception stops and settings.</summary>
public sealed class ExceptionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Breaks on the thrown exception with its type and message.</summary>
    /// <remarks>
    /// Verified by: QaConsole source (throwLine) and independent record (20 visits, no `caught` yet).
    /// </remarks>
    [QaCase("S11-008", "Exception stop details", Priority.P0, Fixture.Console,
        Tools = "debug_exception debug_start debug_stop debug_wait_for_break exception_settings_get "
            + "exception_settings_set startup_project_set",
        VerifiedBy = typeof(ExceptionStopCheck))]
    public Task ExceptionStopDetails() => Run(async test =>
    {
        await test.Call(
            new ExceptionSettingsGet("System.InvalidOperationException"),
            expect: "save breakOnThrown as ${wasThrown}",
            check: ["ok", """["System.InvalidOperationException"].groupName == Common Language Runtime Exceptions"""],
            capture: ["wasThrown", """wasThrown=["System.InvalidOperationException"].breakWhenThrown"""]);

        await test.Call(
            new ExceptionSettingsSet("System.InvalidOperationException", breakOnThrown: true),
            expect: "set",
            check: ["ok", "$ == true"]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at throwLine (${fx.throwLine}) with breakReason exception, after the loop's 20 visits",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == exception",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.throwLine}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugException("${stopId}", "${generation}"),
            expect: """type System.InvalidOperationException, a description containing "qa-throw", a thrown (not """
                + """unhandled) notification""",
            check:
            [
                "ok",
                "exception ~ System.InvalidOperationException",
                "exception ~ qa-throw",
                "evidenceStatus == captured"
            ]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Settings round-trip; CLR group found in any display language.</summary>
    [QaCase("S11-009", "Exception settings read", Priority.P1, Fixture.Console, Tools = "exception_settings_get")]
    public Task ExceptionSettingsRead() => Run(async test =>
    {
        await test.Call(
            new ExceptionSettingsGet("System.InvalidOperationException"),
            expect: "current setting",
            check:
            [
                "ok",
                """["System.InvalidOperationException"].groupName == Common Language Runtime Exceptions""",
                """["System.InvalidOperationException"].breakWhenThrown exists"""]);

        await test.Call(
            new ExceptionSettingsGet(),
            expect: "CLR group listed",
            check: ["ok", "$text ~ Common Language Runtime Exceptions", "#$ > 10"]);
    });
}
