using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S10_UnitTests;

/// <summary>Results of command-line runs and debugging of their host.</summary>
public sealed class TestResultTests(RunFixture fixture) : UnitTestSuite(fixture)
{
    /// <summary>Breaks inside the test body.</summary>
    [QaCase("S10-003", "Debug a test", Priority.P0, Fixture.Tests,
        Tools = "breakpoint_set debug_get_callstack debug_stop debug_wait_for_break test_debug")]
    public Task DebugATest() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.testFile}", "${fx.testLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TestDebug(
                "${fx.testsProject}",
                "FullyQualifiedName=${fx.testName}",
                attachTimeoutSeconds: 60,
                framework: "net10.0"),
            expect: "outcome attached and processId identify the verified owned testhost (the compact attachment "
                + "receipt intentionally omits runId/backend/runner details)",
            check: ["ok", "outcome == attached", "processId > 0"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "a stop; save stopId",
            check: ["ok", "..outcome == stopped", "..stopId exists"],
            capture: ["stopId", "generation"]);

        await test.Step(
            "if that stop's top frames are DebuggerBreakpoint.WaitForDebugger/Break (the documented VSTest bootstrap "
                + "pause), call debug_continue once and debug_wait_for_break again; any other location is a failure",
            () => test.Session.SkipTestHostBootstrap(),
            check: ["topFunction == QaTests.CalculatorTests.PassingAdd", "location ~ ${fx.testFile}:${fx.testLine}"]);

        await test.Call(
            new DebugGetCallstack(),
            expect: "top frame QaTests.CalculatorTests.PassingAdd at ${fx.testFile}:${fx.testLine}",
            check:
            [
                "ok",
                "frames.[0].function == QaTests.CalculatorTests.PassingAdd",
                "frames.[0].location ~ ${fx.testFile}:${fx.testLine}"
            ]);

        await test.Call(
            new DebugStop(),
            expect: "stopped; the owned testhost ended",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
