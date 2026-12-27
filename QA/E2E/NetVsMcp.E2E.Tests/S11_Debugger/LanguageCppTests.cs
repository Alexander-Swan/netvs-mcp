using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Debugging Visual Basic, F# and C++. In the C++ solution.</summary>
public sealed class LanguageCppTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// The native engine stops at its line and evaluates its locals. Blocked, not passed, when the fixture's C++
    /// workload is missing (record the prerequisite as evidence).
    /// </summary>
    [QaCase("S11-014", "C++ debugging", Priority.P1, Fixture.Cpp,
        Tools = "breakpoint_set debug_evaluate debug_start debug_stop debug_wait_for_break startup_project_set")]
    public Task CDebugging() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.cppProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.cppFile}", "${fx.cppLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at ${fx.cppFile}:${fx.cppLine} with i = 0",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.cppFile}:${fx.cppLine}(:|$)"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugEvaluate("total", expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
            expect: "0 (native engine)",
            check: ["ok", """expression.["total"] == 0"""]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
