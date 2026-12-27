using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Snapshots and waiting for a break. In the contract solution.</summary>
public sealed class SnapshotContractTests(RunFixture fixture) : InspectionSuite(fixture)
{
    [QaCase("S12-C002", "Debugger: compact composites preserve pause and source evidence",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_eval_many debug_snapshot")]
    public Task CompactCompositesPreservePauseAndSourceEvidence() => Contract(async test =>
    {
        // Nothing is selected yet: these calls get the frame in which the program stopped.
        var program = await Pause(test, selectCaller: false);

        var snapshot = await test.Ok(
            new DebugSnapshot(include: new[] { "callStack", "locals" }, maxFrames: 4).With(program.Guard));

        var state = snapshot.Get("state");

        test.Check(
            Same(state.Get("stopId"), program.State.Get("stopId"))
                && Same(state.Get("generation"), program.State.Get("generation")),
            "Snapshot changed the guarded pause.");

        test.Check(
            Regex.IsMatch(
                snapshot.Get("callStack").Items("frames")[0].GetString("location")!,
                @"^Program\.cs:[1-9]\d*:")
                && Shows(snapshot.Get("locals").Get("leafLocal"), "7"),
            "Snapshot lost source or local evidence.");

        test.Check(
            snapshot.Get("callStack").Get("state") is null && snapshot.Get("locals").Get("state") is null,
            "Snapshot repeated identical pause state.");

        var batch =
            (await test.Ok(
                new DebugEvalMany(expressions: new[] { "leafLocal", "leafLocal + 1" }).With(program.Guard)))
                .Get("results");

        test.Check(
            Shows(batch.Get("leafLocal"), "7") && Shows(batch.Get("leafLocal + 1"), "8"),
            "Compact batch lost the guarded expression values.");

        // An addition to the former contract: a frame that is asked for wins over the selected one, which has no
        // leafLocal.
        await test.Ok(new DebugSelectFrame(program.Caller));

        var asked = await test.Ok(
            new DebugSnapshot(include: new[] { "callStack", "locals" }, maxFrames: 4, stackFrame: program.Leaf).With(
                program.Guard));

        test.Check(Shows(asked.Get("locals").Get("leafLocal"), "7"), "Snapshot ignored the requested frame.");

        var askedBatch = (await test.Ok(
            new DebugEvalMany(expressions: new[] { "leafLocal", "leafLocal + 1" }, stackFrame: program.Leaf).With(
                program.Guard))).Get("results");

        test.Check(
            Shows(askedBatch.Get("leafLocal"), "7") && Shows(askedBatch.Get("leafLocal + 1"), "8"),
            "Compact batch ignored the requested frame.");
    });

    [QaCase("S12-C019", "Debugger: running snapshots and wait timeouts omit modules", Priority.P0, Fixture.Contracts,
        Tools = "debug_continue debug_snapshot debug_wait_for_break module_list")]
    public Task RunningSnapshotsAndWaitTimeoutsOmitModules() => Contract(async test =>
    {
        await Pause(test);
        await test.Ok(new DebugContinue(timeoutSeconds: 0));

        var waited = await test.Ok(
            new DebugWaitForBreak(
                timeoutSeconds: 1,
                new[] { "modules" },
                moduleOptions: new { name = "LiveFixture.dll" }));

        test.Check(
            waited.Get("state").GetString("mode") == "dbgRunMode"
                && waited.IsTrue("timedOut")
                && waited.Get("modules") is null,
            "Running wait should time out without collecting modules.");

        var running = await test.Ok(new DebugSnapshot(include: new[] { "modules" }));

        test.Check(
            running.Get("state").GetString("mode") == "dbgRunMode" && running.Get("modules") is null,
            "Snapshot queried modules while the debuggee was running.");

        await RefusedModuleList(test, "Standalone module inspection accepted a running debuggee.");
    });

    [QaCase("S12-C020", "Debugger: manual pause returns modules in the wait result", Priority.P0, Fixture.Contracts,
        Tools = "debug_break debug_wait_for_break")]
    public Task ManualPauseReturnsModulesInTheWaitResult() => Contract(async test =>
    {
        var program = await Pause(test);

        await test.Ok(new DebugContinue(timeoutSeconds: 0));
        await test.Ok(new DebugBreak());

        var paused = await test.Ok(
            new DebugWaitForBreak(
                timeoutSeconds: 30,
                new[] { "modules" },
                moduleOptions: new { name = "LiveFixture.dll" }));

        test.Check(
            paused.Get("state").GetString("mode") == "dbgBreakMode" && !paused.IsTrue("timedOut"),
            "Manual pause did not settle in break mode.");

        var module = FixtureModule(test, paused.Get("modules"));

        test.Check(
            module.Path == program.Module.Path && module.ProcessId == program.Module.ProcessId,
            "Resuming and pausing changed the loaded module instance.");
    });

    [QaCase("S12-C021", "Debugger: ended sessions omit snapshot modules and reject module_list",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_snapshot debug_wait_for_break module_list")]
    public Task EndedSessionsOmitSnapshotModulesAndRejectModuleList() => Contract(async test =>
    {
        await Pause(test);
        await Stop(test);

        foreach (var tool in Snapshots)
        {
            var snapshot = await test.Ok(tool, new { include = new[] { "modules" } });

            test.Check(
                snapshot.Get("state").GetString("mode") == "dbgDesignMode" && snapshot.Get("modules") is null,
                "Ended session returned module inspection data.");
        }

        await RefusedModuleList(test, "Standalone module inspection accepted an ended session.");
    });

    /// <summary>The refusal is the caller's to correct, so it does not point to a fault in Visual Studio.</summary>
    private static async Task RefusedModuleList(ContractSteps test, string message)
    {
        await test.Refused(new ModuleList(), "Pause the debugger before listing", message);
        await test.Refused(new ModuleList(), "invalid_request", message);
    }
}
