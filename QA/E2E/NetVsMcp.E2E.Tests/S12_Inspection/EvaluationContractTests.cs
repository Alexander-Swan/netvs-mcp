using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Evaluating and changing values. In the contract solution.</summary>
public sealed class EvaluationContractTests(RunFixture fixture) : InspectionSuite(fixture)
{
    [QaCase("S12-C016", "Debugger: framework top frame returns an invalid evaluation without an RPC fault",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_eval_many debug_evaluate debug_get_threads debug_snapshot thread_get_callstack")]
    public Task FrameworkTopFrameReturnsAnInvalidEvaluationWithoutAnRPCFault() => Contract(async test =>
    {
        var program = await Pause(test);

        var blocked = (await Threads(test))
            .Where(thread => thread.GetString("name") == "RegressionBlockedWorker")
            .ToArray();

        test.Check(blocked.Length == 1, "Blocked worker thread was not found.");
        var threadId = blocked[0].RequiredNumber("id");
        var stack = (await test.Ok(new ThreadGetCallstack(threadId))).Items("frames");

        test.Check(
            stack.Count > 1 && !stack[0].GetString("function")!.Contains("Program.BlockedWorker"),
            "Blocked worker did not pause in framework code.");

        foreach (var frame in new object[] { new { }, new { stackFrame = 1 } })
        {
            var evaluation =
                (await test.Ok(new DebugEvaluate("blockedLocal", threadId: threadId).With(frame))).Get("expression");

            test.Check(
                HasError(evaluation.Get("blockedLocal")),
                "Unavailable expression was not returned as an informative invalid value.");

            test.Check(await Selection(test) == program.Selected, "Framework-frame inspection changed selection.");
        }

        string[] expressions = ["blockedLocal", "blockedLocal + 1"];
        var evaluated = await test.Ok(new DebugEvalMany(expressions, threadId: threadId));
        var batch = evaluated.Get("results") as Dictionary<string, object?>;

        test.Check(
            batch is { Count: 2 } && HasError(batch.Get("blockedLocal")) && HasError(batch.Get("blockedLocal + 1")),
            "Unavailable batch evaluations were not preserved as invalid entries.");

        var watch = Watches(
            (await test.Ok(
                new DebugSnapshot(
                    include: new[] { "watch" },
                    watchExpressions: new[] { "blockedLocal" },
                    threadId: threadId))).Get("watch"));

        test.Check(
            watch is Dictionary<string, object?> { Count: 1 } && HasError(watch.Get("blockedLocal")),
            "Unavailable snapshot watch was not returned as invalid.");

        var callerFrame =
            1 + stack.FindIndex(candidate => candidate.GetString("function")!.Contains("Program.BlockedWorker"));

        test.Check(callerFrame > 1, "Managed caller frame was not found below the framework frame.");

        test.Check(
            Shows(
                (await test.Ok(new DebugEvaluate("blockedLocal", stackFrame: callerFrame, threadId: threadId)))
                    .Get("expression")
                    .Get("blockedLocal"),
                "41"),
            "Explicit managed caller evaluation failed.");

        test.Check(await Selection(test) == program.Selected, "Managed caller inspection changed selection.");
    });

    private static bool HasError(object? value) => !string.IsNullOrWhiteSpace(value.GetString("$error"));
}
