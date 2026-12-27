using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Continue waits for the next stop, and its reply says where that is. In the contract solution.</summary>
public sealed class ContinueContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S11-C013", "Continue: waits for the next stop and for the end of the program",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_set build_solution debug_continue debug_start debug_status debug_wait_for_break "
            + "document_write")]
    public Task WaitsForTheNextStopAndForTheEndOfTheProgram() => Contract(async test =>
    {
        const string Source = """
            using System;
            using System.Threading;
            internal static class Program
            {
                static void Main()
                {
                    int start = Environment.TickCount; // FIRST
                    Thread.Sleep(3000);
                    Show(start);
                    Thread.Sleep(3000);
                }
                static void Show(int value)
                {
                    Console.WriteLine(value); // SECOND
                }
            }
            """;

        var first = await Start(test, Source, "// FIRST", "// SECOND");
        var next = await test.Ok(new DebugContinue());

        test.Check(
            next.GetString("outcome") == "stopped" && next.GetString("breakReason") == "breakpoint",
            "Continue did not wait for a breakpoint that is three seconds away.");

        test.Check(
            StopsAt(next, Source, "// SECOND") && next.GetString("function") == "Program.Show",
            "The reply does not name the line and the function of the new stop.");

        test.Check(
            next.RequiredText("stopId") != first.RequiredText("stopId")
                && next.GetString("stopId") == (await test.Ok(new DebugStatus())).GetString("stopId"),
            "The reply does not identify the current pause.");

        var ended = await test.Ok(new DebugContinue());

        test.Check(
            ended.GetString("outcome") == "exited" && ended.GetString("mode") == "dbgDesignMode",
            "Continue did not wait for the end of the program.");

        test.Check(ended.Get("location") is null, "A program that ended has no location.");
    });

    [QaCase("S11-C014", "Continue: the end of the wait leaves the program running", Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_set build_solution debug_break debug_continue debug_start debug_status "
            + "debug_wait_for_break document_write")]
    public Task TheEndOfTheWaitLeavesTheProgramRunning() => Contract(async test =>
    {
        const string Source = """
            using System;
            using System.Threading;
            internal static class Program
            {
                static void Main()
                {
                    int start = Environment.TickCount; // FIRST
                    while (start != int.MinValue) Thread.Sleep(25);
                }
            }
            """;

        var first = await Start(test, Source, "// FIRST");
        var refused = await test.Try(new DebugContinue(timeoutSeconds: -1));

        test.Check(
            !refused.Succeeded
                && refused.ErrorCode == "invalid_request"
                && (await test.Ok(new DebugStatus())).GetString("stopId") == first.GetString("stopId"),
            "A negative timeout was accepted or moved the program.");

        var waited = await test.Ok(new DebugContinue(timeoutSeconds: 1));

        test.Check(
            waited.GetString("outcome") == "timedOut"
                && waited.GetString("mode") == "dbgRunMode"
                && waited.Get("location") is null,
            "The end of the wait was not reported as a running program.");

        test.Check(
            (await test.Ok(new DebugStatus())).GetString("mode") == "dbgRunMode",
            "The end of the wait stopped the program.");

        await test.Ok(new DebugBreak());
        await test.WaitForBreak();
        var running = await test.Ok(new DebugContinue(timeoutSeconds: 0));

        test.Check(
            running.GetString("outcome") == "running" && running.GetString("mode") == "dbgRunMode",
            "Continue without a wait did not return while the program runs.");
    });

    [QaCase("S11-C015", "Continue: an exception thrown by a library names the calling line",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_set build_solution debug_continue debug_start debug_wait_for_break document_write")]
    public Task AnExceptionThrownByALibraryNamesTheCallingLine() => Contract(async test =>
    {
        const string Source = """
            using System;
            internal static class Program
            {
                static void Main()
                {
                    int start = Environment.TickCount; // FIRST
                    Console.WriteLine(int.Parse("not a number" + start)); // THROWS
                }
            }
            """;

        await Start(test, Source, "// FIRST");
        var thrown = await test.Ok(new DebugContinue());

        test.Check(
            thrown.GetString("outcome") == "stopped" && thrown.GetString("breakReason") == "exception",
            "Continue did not stop at the unhandled exception.");

        test.Check(StopsAt(thrown, Source, "// THROWS"), "The reply does not name the line that called the library.");
    });

    /// <summary>Builds the program, stops at the first marked line and returns that pause.</summary>
    private static async Task<object?> Start(ContractSteps test, string source, params string[] markers)
    {
        var path = test.PathOf("Program.cs");
        await test.Write(path, source, save: true);
        await test.Build("Continue fixture did not build.");

        foreach (var marker in markers)
        {
            await test.Ok(new BreakpointSet(path, LineOf(source, marker), groupName: test.Group));
        }

        await test.Ok(new DebugStart());
        var pause = await test.WaitForBreak();
        test.Check(pause.GetString("breakReason") == "breakpoint", "The first breakpoint was not reached.");

        return pause;
    }

    private static bool StopsAt(object? reply, string source, string marker) =>
        $"{reply.GetString("location")}:".StartsWith($"Program.cs:{LineOf(source, marker)}:");
}
