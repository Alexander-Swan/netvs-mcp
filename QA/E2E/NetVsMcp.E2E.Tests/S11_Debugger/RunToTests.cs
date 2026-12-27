using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Run-to keeps the caller's breakpoints.</summary>
public sealed class RunToTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Source = """
        using System;
        using System.Threading;
        internal static class Program
        {
            static void Main()
            {
                int start = Environment.TickCount; // START
                int earlier = start + 1; // EARLIER
                int target = earlier + 1; // TARGET
                while (target != int.MinValue) Thread.Sleep(25);
            }
            static void Sentinel() { Console.WriteLine("sentinel"); } // SENTINEL
            static void NeverReached() { Console.WriteLine("never"); } // NEVER
        }
        """;

    [QaCase("S11-C002", "RunTo: a wrong process guard fails before creating breakpoints or resuming",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_list debug_run_to debug_status process_list_debugged")]
    public Task AWrongProcessGuardFailsBeforeCreatingBreakpointsOrResuming() => Contract(async test =>
    {
        await Start(test);
        var request = await Request(test);
        var before = (await test.Ok(new BreakpointList())).Items().Count;
        var rejected = await test.Try((request with { ProcessId = int.MaxValue }).Call);
        var after = (await test.Ok(new BreakpointList())).Items().Count;

        test.Check(
            !rejected.Succeeded
                && rejected.ErrorCode == "invalid_request"
                && (await test.Ok(new DebugStatus())).GetString("stopId") == request.StopId
                && after == before,
            "Wrong-process run-to mutated debugger state or created artifacts.");
    });

    [QaCase("S11-C003", "RunTo: exact target hit removes only owned breakpoints", Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_list debug_run_to debug_snapshot debug_status process_list_debugged vs_events")]
    public Task ExactTargetHitRemovesOnlyOwnedBreakpoints() => Contract(async test =>
    {
        await Start(test);
        var request = await Request(test);
        var before = await test.EventCursor();
        var result = await test.Ok(request.Call);
        test.Check(result.GetString("outcome") == "reachedLocation", "Run-to did not verify its target.");

        test.Check(StoppedAt(result, "// TARGET")
            && result.Get("state").GetString("stopId") != request.StopId,
        "Run-to did not return a new pause at the requested location.");

        var points = (await test.Ok(new BreakpointList())).Items();

        test.Check(
            points.Count(point => point.GetString("groupName") == test.Group) == 2,
            "An existing fixture breakpoint was removed.");

        test.Check(
            !points.Any(point => point.GetString("groupName")?.StartsWith("run-to-") == true),
            "A temporary owned breakpoint remained.");

        var (position, owner) = (before.RequiredNumber("watermark"), (string?)null);

        await test.WaitFor("run-to owner-correlated pushed events", async () =>
        {
            var batch = await test.Ok(new VsEvents(before.RequiredText("epoch"), position, timeoutSeconds: 1));
            position = batch.RequiredNumber("watermark");

            foreach (var item in batch.Items("events"))
            {
                if (item.Is("runTo.accepted"))
                {
                    owner = item.GetString("operationId");
                }

                if (owner is not null && item.Is("runTo.completed") && item.GetString("operationId") == owner)
                {
                    return item;
                }
            }

            return null;
        }, seconds: 10);
    });

    [QaCase("S11-C004", "RunTo: an already reached location returns without advancing again",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_run_to debug_status process_list_debugged")]
    public Task AnAlreadyReachedLocationReturnsWithoutAdvancingAgain() => Contract(async test =>
    {
        await Start(test);
        await test.Ok((await Request(test)).Call);
        var request = await Request(test);
        var result = await test.Ok(request.Call);

        test.Check(
            result.GetString("outcome") == "alreadyAtLocation"
                && result.Get("state").GetString("stopId") == request.StopId,
            "Run-to advanced past an already reached target.");
    });

    [QaCase("S11-C005", "RunTo: a caller breakpoint at the target is never adopted or deleted",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_group_remove breakpoint_list breakpoint_set debug_restart debug_run_to debug_status "
            + "debug_wait_for_break dialog_list execute_command process_list_debugged window_activate")]
    public Task ACallerBreakpointAtTheTargetIsNeverAdoptedOrDeleted() => Contract(async test =>
    {
        await Start(test);
        var targetGroup = test.Group + "-target";
        await test.Ok(new BreakpointSet(test.PathOf("Program.cs"), Line("// TARGET"), groupName: targetGroup));
        await Restart(test);
        var result = await test.Ok((await Request(test)).Call);
        var points = (await test.Ok(new BreakpointList())).Items();

        test.Check(result.GetString("outcome") == "reachedLocation"
            && StoppedAt(result, "// TARGET")
            && points.Count(point => point.GetString("groupName") == targetGroup) == 1,
            "A caller breakpoint at the same target was changed, deleted, or prevented an independently owned run-to.");
    });

    [QaCase("S11-C006", "RunTo: an earlier caller breakpoint is preserved and reported distinctly",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_list breakpoint_set debug_restart debug_run_to debug_status debug_wait_for_break "
            + "execute_command process_list_debugged")]
    public Task AnEarlierCallerBreakpointIsPreservedAndReportedDistinctly() => Contract(async test =>
    {
        await Start(test);
        await test.Ok(new BreakpointSet(test.PathOf("Program.cs"), Line("// EARLIER"), groupName: test.Group));
        await Restart(test);
        var result = await test.Ok((await Request(test)).Call);

        test.Check(
            result.GetString("outcome") == "stoppedElsewhere"
                && result.Get("state").GetString("mode") == "dbgBreakMode"
                && result.Get("cleanup").IsTrue("complete"),
            "Run-to hid an earlier unrelated stop or failed its cleanup.");

        test.Check(
            (await test.Ok(new BreakpointList())).Items().Count(breakpoint =>
                breakpoint.GetString("groupName") == test.Group) == 3,
            "Run-to removed caller-owned breakpoints.");
    });

    [QaCase("S11-C007", "RunTo: a timeout removes its breakpoint and leaves execution running",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_run_to debug_status process_list_debugged")]
    public Task ATimeoutRemovesItsBreakpointAndLeavesExecutionRunning() => Contract(async test =>
    {
        await Start(test);

        var request = await Request(test) with { Line = Line("// NEVER"), TimeoutSeconds = 1 };
        var result = await test.Ok(request.Call);

        test.Check(
            result.GetString("outcome") == "timedOut"
                && result.Get("state").GetString("mode") == "dbgRunMode"
                && result.Get("cleanup").IsTrue("complete"),
            "Run-to timeout claimed success, stopped the target, or left an owned breakpoint.");
    });

    [QaCase("S11-C008", "RunTo: stale pause cannot issue another execution command", Priority.P0, Fixture.Contracts,
        Tools = "debug_break debug_run_to debug_status debug_wait_for_break process_list_debugged")]
    public Task StalePauseCannotIssueAnotherExecutionCommand() => Contract(async test =>
    {
        await Start(test);
        await test.Ok(new DebugContinue(timeoutSeconds: 0));
        await test.Ok(new DebugBreak());
        await test.WaitForBreak();
        var request = await Request(test) with { StopId = "expired-stop" };
        var before = await test.Ok(new DebugStatus());
        var rejected = await test.Try(request.Call);
        var after = await test.Ok(new DebugStatus());

        test.Check(
            !rejected.Succeeded
                && rejected.ErrorCode == "stale_debugger_context"
                && before.GetString("stopId") == after.GetString("stopId"),
            "A stale pause changed execution.");
    });

    /// <summary>The arguments of <c>debug_run_to</c>, guarded by the current pause.</summary>
    private sealed record RunTo(string Path, int Line, string StopId, long Generation, long ProcessId)
    {
        public int TimeoutSeconds { get; init; } = 15;

        public DebugRunTo Call => new(Path, Line, StopId, Generation, ProcessId, timeoutSeconds: TimeoutSeconds);
    }

    private static int Line(string marker) => LineOf(Source, marker);

    private static bool StoppedAt(
        object? result,
        string marker) => result.GetString("hitLocation")?.StartsWith($"Program.cs:{Line(marker)}:") == true;

    /// <summary>Starts the program and waits for its pause at the first marker.</summary>
    private static async Task Start(ContractSteps test)
    {
        await test.Write(test.PathOf("Program.cs"), Source, save: true);
        await test.Build("Run-to fixture did not build.");

        foreach (var marker in new[] { "// START", "// SENTINEL" })
        {
            await test.Ok(new BreakpointSet(test.PathOf("Program.cs"), Line(marker), groupName: test.Group));
        }

        await test.Ok(new DebugStart());
        await test.WaitForBreak();
    }

    private static async Task Restart(ContractSteps test)
    {
        var before = (await test.Ok(new DebugStatus())).GetInteger("generation");
        var operationId = (await test.Ok(new DebugRestart())).Get("operation").GetString("operationId");

        await test.WaitFor("owned restart operation and fresh pause", async () =>
        {
            var current = await test.Ok(new DebugStatus(operationId: operationId));

            return current.GetString("mode") == "dbgBreakMode"
                && current.GetInteger("generation") > before
                && current.GetString("stopId") is { Length: > 0 }
                ? current
                : null;
        }, seconds: 60);

        await test.WaitForBreak();
    }

    private static async Task<RunTo> Request(ContractSteps test)
    {
        var state = await test.Ok(new DebugStatus());
        var processes = (await test.Ok(new ProcessListDebugged())).Items();

        test.Check(
            state.GetString("mode") == "dbgBreakMode" && processes.Count == 1,
            "Run-to fixture must have one paused process.");

        return new RunTo(
            test.PathOf("Program.cs"),
            Line("// TARGET"),
            state.RequiredText("stopId"),
            state.RequiredNumber("generation"),
            processes[0].RequiredNumber("id"));
    }
}
