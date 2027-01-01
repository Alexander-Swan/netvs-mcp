using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>A snapshot that first steps, continues or breaks. In the contract solution.</summary>
public sealed class SnapshotActionContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Source = """
        using System;
        using System.Threading;
        internal static class Program
        {
            static void Main()
            {
                int value = 1; // FIRST
                value = Twice(value); // CALL
                value += 10; // AFTER
                Thread.Sleep(1000);
                Console.WriteLine(value); // LAST
                while (value != int.MinValue) Thread.Sleep(25);
            }
            static int Twice(int number)
            {
                return number * 2; // INSIDE
            }
        }
        """;

    private static readonly string[] Sections = ["callStack", "locals"];

    [QaCase("S12-C024", "Snapshot: an action is carried out once, before the inspection", Priority.P0,
        Fixture.Contracts,
        Tools = "breakpoint_set build_solution debug_snapshot debug_start debug_status debug_wait_for_break "
            + "document_write")]
    public Task AnActionIsCarriedOutOnce() => Contract(async test =>
    {
        var path = test.PathOf("Program.cs");
        await test.Write(path, Source, save: true);
        await test.Build("Snapshot action fixture did not build.");

        foreach (var marker in new[] { "// FIRST", "// LAST" })
        {
            await test.Ok(new BreakpointSet(path, LineOf(Source, marker), groupName: test.Group));
        }

        await test.Ok(new DebugStart());
        var first = await test.WaitForBreak();
        test.Check(first.GetString("breakReason") == "breakpoint", "The first breakpoint was not reached.");

        // Each step starts where the one before ended, so a step that ran twice would show in the next line.
        var call = await Act(test, "stepOver", first);
        StoppedAt(test, call, "// CALL", "stepOver");
        test.Check(Shows(call.Get("locals").Get("value"), "1"), "The locals are not those after the step.");

        var inside = await Act(test, "stepInto", call.Get("state"));
        StoppedAt(test, inside, "// INSIDE", "stepInto", "{");
        test.Check(Shows(inside.Get("locals").Get("number"), "1"), "The locals are not those of the called method.");

        var returned = await Act(test, "stepOut", inside.Get("state"));
        StoppedAt(test, returned, "// CALL", "stepOut");

        var after = await Act(test, "stepOver", returned.Get("state"));
        StoppedAt(test, after, "// AFTER", "the second stepOver");
        test.Check(Shows(after.Get("locals").Get("value"), "2"), "The called method did not run exactly once.");

        var stale = await test.Try(
            new DebugSnapshot("stepOver", Sections, 5_000, expectedStopId: first.RequiredText("stopId")));

        test.Check(!stale.Succeeded, "A snapshot for an earlier pause was not refused.");

        test.Check(
            (await test.Ok(new DebugStatus())).GetString("stopId") == after.Get("state").GetString("stopId"),
            "The refused snapshot moved the program.");

        var last = await Act(test, "continue", after.Get("state"));
        StoppedAt(test, last, "// LAST", "continue");
        test.Check(Shows(last.Get("locals").Get("value"), "12"), "Continue does not show the values of the new stop.");

        var running = await test.Ok(new DebugSnapshot("continue", Sections, settleTimeoutMilliseconds: 500));

        test.Check(
            running.IsTrue("timedOut") && running.Get("state").GetString("mode") == "dbgRunMode",
            $"A program that runs on is not reported as such: {Json.Write(running)}");

        test.Check(
            (await test.Ok(new DebugStatus())).GetString("mode") == "dbgRunMode",
            "The end of the wait did not leave the program running.");

        var paused = (await test.Ok(new DebugSnapshot("break", Sections, settleTimeoutMilliseconds: 10_000)))
            .Get("state");

        test.Check(
            paused.GetString("mode") == "dbgBreakMode" && paused.GetString("breakReason") == "manualPause",
            $"Break did not pause the program: {Json.Write(paused)}");
    });

    /// <summary>Acts on exactly this pause.</summary>
    private static Task<object?> Act(ContractSteps test, string action, object? pause) => test.Ok(
        new DebugSnapshot(
            action,
            Sections,
            settleTimeoutMilliseconds: 10_000,
            expectedStopId: pause.RequiredText("stopId"),
            expectedGeneration: pause.RequiredNumber("generation")));

    /// <param name="before">A step into a method stops at its brace, the line before the marker.</param>
    private static void StoppedAt(
        ContractSteps test,
        object? snapshot,
        string marker,
        string action,
        string? before = null)
    {
        var line = LineOf(Source, marker) - (before is null ? 0 : 1);
        var location = snapshot.Get("callStack").Items("frames").FirstOrDefault().GetString("location");

        test.Check(
            snapshot.Get("state").GetString("mode") == "dbgBreakMode"
                && $"{location}:".StartsWith($"Program.cs:{line}:"),
            $"After {action} the program is at {location}, not at line {line}.");
    }
}
