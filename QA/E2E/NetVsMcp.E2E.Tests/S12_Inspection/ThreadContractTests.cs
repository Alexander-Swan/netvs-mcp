using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Threads and what each of them runs. In the contract solution.</summary>
public sealed class ThreadContractTests(RunFixture fixture) : InspectionSuite(fixture)
{
    /// <summary>Only the worker thread has this local, so a tool that looks at another thread cannot find it.</summary>
    private const string WorkerLocal = "workerLocal";

    /// <summary>
    /// Variants: Debugger: thread evaluation with explicitFrame=False, Debugger: thread evaluation with
    /// explicitFrame=True.
    /// </summary>
    [QaCase("S12-C017", "Debugger: thread evaluation with explicitFrame=$explicitFrame", Priority.P0, Fixture.Contracts,
        Tools = "debug_evaluate debug_get_threads")]
    public Task ThreadEvaluationWithExplicitFrameExplicitFrame() => Contract(async test =>
    {
        var program = await Pause(test);

        var (threadId, stackFrame) = await FindWorker(test);

        foreach (var frame in new object[] { new { }, new { stackFrame } })
        {
            test.Check(
                Shows(
                    (await test.Ok(new DebugEvaluate(WorkerLocal, threadId: threadId).With(frame)))
                        .Get("expression")
                        .Get(WorkerLocal),
                    "73"),
                "Inspection did not evaluate in the requested thread.");

            test.Check(await Selection(test) == program.Selected, "Thread inspection changed the original selection.");
        }
    });

    /// <summary>
    /// Variants: Debugger: thread-scoped debug_get_locals preserves selection, Debugger: thread-scoped debug_eval_many
    /// preserves selection, Debugger: thread-scoped debug_snapshot preserves selection, Debugger: thread-scoped
    /// debug_wait_for_break preserves selection, Debugger: thread-scoped watch_add preserves selection, Debugger:
    /// thread-scoped watch_list preserves selection, Debugger: thread-scoped debug_set_variable preserves selection,
    /// Debugger: thread-scoped immediate_execute preserves selection.
    /// </summary>
    [QaCase("S12-C018", "Debugger: thread-scoped $tool preserves selection", Priority.P0, Fixture.Contracts,
        Tools = "debug_eval_many debug_evaluate debug_get_threads debug_set_variable debug_snapshot "
            + "debug_wait_for_break immediate_execute watch_add")]
    public Task ThreadScopedToolPreservesSelection() => Contract(async test =>
    {
        var program = await Pause(test);

        var (threadId, stackFrame) = await FindWorker(test);
        var moduleOptions = new { processId = program.Module.ProcessId, name = "LiveFixture.dll" };
        string[] expressions = [WorkerLocal];
        var expected = "73";

        try
        {
            foreach (var tool in new[]
            {
                "debug_get_locals",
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
                    "debug_eval_many" => new { expressions },
                    "debug_snapshot" => new
                    {
                        include = new[] { "callStack", "locals", "watch", "modules" },
                        watchExpressions = expressions,
                        moduleOptions
                    },
                    "debug_wait_for_break" => new
                    {
                        include = new[] { "locals", "watch", "modules" },
                        watchExpressions = expressions,
                        moduleOptions
                    },
                    "watch_add" => new { expression = expressions[0] },
                    "debug_set_variable" => new { name = expressions[0], value = "74" },
                    "immediate_execute" => new { statement = expressions[0] },
                    _ => new { },
                };

                var result = await test.Ok(tool, new { threadId, stackFrame }, arguments);

                if (tool == "debug_set_variable")
                {
                    expected = "74";
                }

                object?[] values = tool switch
                {
                    "debug_get_locals" or "watch_list" => [result.Get(WorkerLocal)],
                    "debug_eval_many" => [result.Get("results").Get(WorkerLocal)],
                    "debug_snapshot" or "debug_wait_for_break" =>
                        [result.Get("locals").Get(WorkerLocal), Watches(result.Get("watch")).Get(WorkerLocal)],
                    "immediate_execute" => [(result as string)?.Split(' ')[0]],
                    _ => [result],
                };

                test.Check(
                    values.All(value => Shows(value, expected)),
                    $"{tool} did not work in the requested thread: {Json.Write(result)}");

                if (Snapshots.Contains(tool))
                {
                    var module = FixtureModule(test, result.Get("modules"));

                    test.Check(
                        module.Path == program.Module.Path && module.ProcessId == program.Module.ProcessId,
                        "Thread targeting changed the module query scope.");
                }

                if (tool == "debug_snapshot")
                {
                    test.Check(
                        CurrentFrames(result.Get("callStack")).Length == 0,
                        "Another thread incorrectly marked a frame current at the same depth.");
                }

                test.Check(await Selection(test) == program.Selected, $"{tool} changed the original selection.");
            }
        }
        finally
        {
            await test.Try(new WatchRemove(expressions[0]));
        }
    });

    private static async Task<(long ThreadId, int Frame)> FindWorker(ContractSteps test)
    {
        var worker = (await Threads(test))
            .Where(thread => thread.GetString("name") == "RegressionWorker")
            .ToArray();

        test.Check(worker.Length == 1 && !worker[0].IsTrue("isCurrent"), "Controlled second thread was not found.");
        var threadId = worker[0].RequiredNumber("id");

        var frame =
            1
                + (await test.Ok(new ThreadGetCallstack(threadId))).Items("frames").FindIndex(candidate =>
                    candidate.GetString("function")!.Contains("Program.Worker"));

        test.Check(frame > 0, "Worker method was not found in the second thread stack.");

        return (threadId, frame);
    }
}
