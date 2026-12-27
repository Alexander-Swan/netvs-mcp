using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>What several test classes of this area need.</summary>
public abstract class InspectionSuite(RunFixture fixture) : QaSuite(fixture)
{
    private protected static readonly string[] Snapshots = ["debug_snapshot", "debug_wait_for_break"];
    private protected static readonly string[] ModuleTools = ["module_list", .. Snapshots];

    private protected sealed record Module(string Path, long ProcessId, string? SymbolLoad);

    /// <summary>The pause in <c>Leaf</c>, with the frame of <c>Caller</c> selected.</summary>
    private protected sealed record PausedProgram(object? Reply, Module Module, long Caller, long Leaf, string Selected)
    {
        public object? State => Reply.Get("state");
        public List<object?> Frames => Reply.Get("callStack").Items("frames");
        public object Guard =>
            new { expectedStopId = State.Get("stopId"), expectedGeneration = State.Get("generation") };
    }

    /// <param name="selectCaller">Off for a case that needs the debugger as the stop left it. <see
    /// cref="PausedProgram.Selected"/> is empty then.</param>
    private protected static async Task<PausedProgram> Pause(ContractSteps test, bool selectCaller = true)
    {
        test.Check(
            (await test.Ok(new BuildAndGetErrors())).Get("build").GetInteger("lastBuildInfo") == 0,
            "Debugger fixture failed to build.");

        var line = LineOf(await SharedFile.ReadAllTextAsync(test.PathOf("Program.cs")), "REGRESSION_BREAKPOINT");
        await test.Ok(new BreakpointSet("Program.cs", line, groupName: test.Group));
        await test.Ok(new DebugStart());

        var paused = await test.Ok(
            new DebugWaitForBreak(
                timeoutSeconds: 60,
                new[] { "callStack", "locals", "modules" },
                maxFrames: 20,
                moduleOptions: new { name = "lIvEfIxTuRe.DlL" }));

        test.Check(
            paused.Get("state").GetString("mode") == "dbgBreakMode"
                && paused.Get("state").GetString("breakReason") == "breakpoint",
            "Fixture did not pause with a breakpoint reason.");

        var module = FixtureModule(test, paused.Get("modules"));

        long Frame(string method) =>
            paused.Get("callStack")
                .Items("frames")
                .First(frame => frame.GetString("function")!.Contains(method))
                .GetInteger("index")!.Value;

        var (caller, leaf) = (Frame("Caller"), Frame("Leaf"));

        if (!selectCaller)
        {
            return new PausedProgram(paused, module, caller, leaf, "");
        }

        await test.Ok(new DebugSelectFrame(caller));

        return new PausedProgram(paused, module, caller, leaf, await Selection(test));
    }

    private protected static async Task Stop(ContractSteps test)
    {
        await test.Ok(new DebugStop());

        var state = await test.WaitFor(
            "debugger fixture shutdown",
            async () =>
                await test.Ok(new DebugStatus()) is var status && status.GetString("mode") == "dbgDesignMode"
                    ? status
                    : null,
            seconds: 30);

        test.Check(state.Get("breakReason") is null, "Debugger cleanup left a pause or stale break reason.");
    }

    /// <summary>The current thread, and a local that only the selected caller has.</summary>
    private protected static async Task<string> Selection(ContractSteps test)
    {
        var threads = (await Threads(test))
            .Where(thread => thread.IsTrue("isCurrent"))
            .ToArray();

        var value =
            (await test.Ok(new DebugEvaluate("callerLocal", includeContext: true)))
                .Get("expression")
                .Get("callerLocal");

        test.Check(threads.Length == 1 && Shows(value, "42"), "Selected thread or caller context is missing.");

        return $"{threads[0].Get("id")}:{value}";
    }

    private protected static async Task<List<object?>> Threads(ContractSteps test) =>
        (await test.Ok(new DebugGetThreads())).Items("threads");

    private protected static Module FixtureModule(ContractSteps test, object? listed)
    {
        var processes = listed.Items("processes");

        test.Check(
            listed.Get("supported") is not false && processes.Count == 1,
            $"Concord module listing is unavailable: {listed.Get("message")}");

        var modules = processes[0].Items("modules");

        test.Check(
            modules.Count == 1 && modules[0].GetString("path") == "bin/Debug/net10.0/LiveFixture.dll",
            "Module filter did not return exactly the fixture assembly.");

        test.Check(
            processes[0].GetInteger("processId") > 0 && modules[0].GetString("symbols") == ".pdb",
            "Fixture PID or loaded PDB was missing.");

        return new Module(
            modules[0].GetString("path")!,
            processes[0].GetInteger("processId")!.Value,
            modules[0].GetString("symbolLoadInformation"));
    }

    private protected static long?[] CurrentFrames(object? stack) => [.. stack.Items("frames")
        .Where(frame => frame.IsTrue("isCurrent"))
        .Select(frame => frame.GetInteger("index"))];

    private protected static object? Watches(object? listed) => listed.Get("watches") ?? listed;

    private protected static bool Same(object? left, object? right) => JsonValue.AreEqual(left, right);
}
