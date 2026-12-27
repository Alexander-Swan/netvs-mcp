using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Call stack, locals and the selected frame. In the contract solution.</summary>
public sealed class FrameContractTests(RunFixture fixture) : InspectionSuite(fixture)
{
    [QaCase("S12-C001", "Debugger: frames, threads, break reasons, modules, and symbols",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_group_remove breakpoint_set build_and_get_errors debug_break debug_continue "
            + "debug_eval_many debug_evaluate debug_expand debug_get_callstack debug_get_locals debug_get_threads "
            + "debug_select_frame debug_set_variable debug_snapshot debug_start debug_status debug_step debug_stop "
            + "debug_wait_for_break immediate_execute module_list process_list_debugged thread_get_callstack "
            + "watch_add watch_list watch_remove")]
    public Task FramesThreadsBreakReasonsModulesAndSymbols() => Contract(async test =>
    {
        var program = await Pause(test);

        test.Check(
            !program.Reply.IsTrue("timedOut") && program.Reply.Get("unrecognizedInclude") is null,
            "Module wait timed out or did not recognize the modules section.");

        test.Check(program.Module.SymbolLoad is null, "Wait fetched symbol-search diagnostics without opting in.");
        var small = await test.Ok(new DebugGetCallstack(maxFrames: 1));

        test.Check(
            small.Items("frames").Count == 1 && small.IsTrue("hasMore"),
            "Call stack limit or hasMore is incorrect.");

        test.Check(
            Shows(
                (await test.Ok(new DebugEvaluate("callerLocal", includeContext: true)))
                    .Get("expression")
                    .Get("callerLocal"),
                "42"),
            "Selected caller context is incorrect.");

        try
        {
            foreach (var tool in new[]
            {
                "debug_get_locals",
                "debug_evaluate",
                "debug_eval_many",
                "debug_snapshot",
                "debug_wait_for_break",
                "watch_add",
                "watch_list",
                "debug_set_variable",
                "immediate_execute"
            })
            {
                object arguments = tool switch
                {
                    "debug_evaluate" or "watch_add" => new { expression = "leafLocal" },
                    "debug_eval_many" => new { expressions = new[] { "leafLocal", "leafLocal + 1" } },
                    "debug_snapshot" => new
                    {
                        include = new[] { "callStack", "locals", "watch" },
                        watchExpressions = new[] { "leafLocal" }
                    },
                    "debug_wait_for_break" => new
                    {
                        include = new[] { "locals", "watch" },
                        watchExpressions = new[] { "leafLocal" }
                    },
                    "debug_set_variable" => new { name = "leafLocal", value = "8" },
                    "immediate_execute" => new { statement = "leafLocal" },
                    _ => new { },
                };

                var result = await test.Ok(tool, new { stackFrame = program.Leaf }, arguments);

                test.Check(await Selection(test) == program.Selected, $"{tool} changed the selected frame or thread.");

                if (tool == "debug_get_locals")
                {
                    test.Check(Shows(result.Get("leafLocal"), "7"), "Scoped locals came from the wrong frame.");
                }

                if (tool == "debug_evaluate")
                {
                    test.Check(Shows(result.Get("expression").Get("leafLocal"), "7"), "Scoped evaluation failed.");
                }
            }
        }
        finally
        {
            await test.Try(new WatchRemove("leafLocal"));
        }

        test.Check(
            Shows(
                (await test.Ok(new DebugEvaluate("leafLocal", stackFrame: program.Leaf)))
                    .Get("expression")
                    .Get("leafLocal"),
                "8"),
            "Scoped assignment did not update the leaf local.");

        foreach (var (invalid, reason) in new (object, string)[]
        {
            (new { stackFrame = 0 }, "stackFrame must be 1 or greater"),
            (new { threadId = 0 }, "threadId must be 1 or greater"),
            (new { stackFrame = 99999 }, "stackFrame must identify an available frame"),
            (new { threadId = int.MaxValue }, "Thread was not found")
        })
        {
            await test.Refused(new DebugGetLocals().With(invalid), reason, "Invalid frame/thread was accepted.");

            test.Check(await Selection(test) == program.Selected, "Failed inspection changed selection.");
        }

        await test.Ok(new DebugSelectFrame(program.Leaf));
        await test.Ok(new DebugStep("Over"));
        var step = (await test.Ok(new DebugWaitForBreak(timeoutSeconds: 30, new[] { "callStack" }))).Get("state");

        test.Check(
            step.GetString("mode") == "dbgBreakMode" && step.GetString("breakReason") == "stepCompleted",
            "Step did not expose stepCompleted.");

        await Stop(test);
    });

    [QaCase("S12-C003", "Debugger: stack locals evaluations and watches share exact caller identity",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_eval_many debug_evaluate debug_get_callstack debug_get_locals watch_add watch_list "
            + "watch_remove")]
    public Task StackLocalsEvaluationsAndWatchesShareExactCallerIdentity() => Contract(async test =>
    {
        var program = await Pause(test);
        const string Watch = "callerLocal + 0";

        try
        {
            var stack = await test.Ok(new DebugGetCallstack(maxFrames: 20).With(program.Guard));
            var current = stack.Items("frames").First(frame => frame.GetInteger("index") == program.Caller);

            test.Check(
                Regex.IsMatch(current.GetString("location")!, @"^Program\.cs:[1-9]\d*(:|$)"),
                "Managed caller source position was not exposed.");

            var locals = await test.Ok(new DebugGetLocals().With(program.Guard));

            var evaluation =
                await test.Ok(new DebugEvaluate(expression: "callerLocal", includeContext: true).With(program.Guard));

            var batch = await test.Ok(
                new DebugEvalMany(expressions: new[] { "callerLocal", "callerLocal + 1" }).With(program.Guard));

            await test.Ok(new WatchAdd(expression: Watch).With(program.Guard));
            var watches = await test.Ok(new WatchList().With(program.Guard));
            var context = evaluation.Get("context");

            test.Check(
                context.GetInteger("frameIndex") == program.Caller
                    && context.GetInteger("processId") == program.Module.ProcessId
                    && Same(evaluation.Get("state").Get("stopId"), program.State.Get("stopId")),
                "Evaluation context did not identify the guarded caller.");

            test.Check(
                Shows(locals.Get("callerLocal"), "42")
                    && Shows(evaluation.Get("expression").Get("callerLocal"), "42")
                    && Shows(batch.Get("results").Get("callerLocal + 1"), "43")
                    && Shows(Watches(watches).Get(Watch), "42"),
                "Guarded inspection mixed values from different frames.");
        }
        finally
        {
            await test.Try(new WatchRemove(Watch));
        }
    });

    [QaCase("S12-C004", "Debugger: stack and watch guards reject stale tokens without adding artifacts",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_get_callstack watch_add watch_list watch_remove")]
    public Task StackAndWatchGuardsRejectStaleTokensWithoutAddingArtifacts() => Contract(async test =>
    {
        var program = await Pause(test);
        const string Watch = "callerLocal + 9001";
        var stale = new { expectedStopId = "stale-live-context", expectedGeneration = program.State.Get("generation") };

        try
        {
            foreach (var tool in new[] { "debug_get_callstack", "watch_list", "watch_add" })
            {
                var rejected = await test.Try(tool, stale, tool == "watch_add" ? new { expression = Watch } : new { });

                test.Check(
                    !rejected.Succeeded && rejected.ErrorCode == "stale_debugger_context",
                    $"{tool} accepted a stale pause guard.");
            }

            test.Check(
                Watches(await test.Ok(new WatchList())).Get(Watch) is null,
                "Rejected watch addition left a saved expression.");
        }
        finally
        {
            await test.Try(new WatchRemove(Watch));
        }
    });

    [QaCase("S12-C005", "Debugger: explicit leaf identity does not replace the selected caller",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_evaluate debug_get_locals")]
    public Task ExplicitLeafIdentityDoesNotReplaceTheSelectedCaller() => Contract(async test =>
    {
        var program = await Pause(test);

        test.Check(
            Shows((await test.Ok(new DebugGetLocals(stackFrame: program.Leaf))).Get("leafLocal"), "7"),
            "Targeted inspection did not identify the leaf frame.");

        var caller = await test.Ok(new DebugEvaluate("callerLocal", includeContext: true));

        test.Check(
            caller.Get("context").GetInteger("frameIndex") == program.Caller
                && Shows(caller.Get("expression").Get("callerLocal"), "42"),
            "Targeted inspection changed the selected caller.");
    });

    [QaCase("S12-C007", "Debugger: selected frame metadata identifies the caller", Priority.P0, Fixture.Contracts,
        Tools = "debug_get_callstack")]
    public Task SelectedFrameMetadataIdentifiesTheCaller() => Contract(async test =>
    {
        var program = await Pause(test);
        var stack = await test.Ok(new DebugGetCallstack(maxFrames: 20));

        test.Check(
            CurrentFrames(stack) is [var current] && current == program.Caller,
            $"Selected frame metadata is incorrect: {JsonValue.Text(stack)}");
    });

    [QaCase("S12-C008", "Debugger: recursive frame selection is unique and snapshots preserve it",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_get_threads debug_select_frame debug_snapshot")]
    public Task RecursiveFrameSelectionIsUniqueAndSnapshotsPreserveIt() => Contract(async test =>
    {
        var program = await Pause(test);

        var recursive = program.Frames
            .Where(frame => frame.GetString("function")!.Contains("Recurse"))
            .Select(frame => frame.RequiredNumber("index"))
            .ToArray();

        test.Check(recursive.Length == 3, "Expected three recursive frames.");
        var threadId = (await Threads(test)).First(thread => thread.IsTrue("isCurrent")).Get("id");

        foreach (var index in recursive)
        {
            await test.Ok(new DebugSelectFrame(index));

            foreach (var scoped in new[] { false, true })
            {
                var snapshot = await test.Ok(
                    new DebugSnapshot(include: new[] { "callStack" }, maxFrames: 30).With(
                        scoped ? new { stackFrame = program.Leaf, threadId } : new { }));

                test.Check(
                    CurrentFrames(snapshot.Get("callStack")) is [var current] && current == index,
                    $"Snapshot selected the wrong recursive frame (scoped={scoped}, frame={index}).");
            }
        }
    });
}
