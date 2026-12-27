using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S12_Inspection;

/// <summary>Threads and what each of them runs.</summary>
public sealed class ThreadTests(RunFixture fixture) : InspectionSuite(fixture)
{
    /// <summary>A frozen thread makes no progress during a continue; thawing resumes it.</summary>
    /// <remarks>Verified by: WorkerCount before and after each interval.</remarks>
    [QaCase("S12-005", "Threads, switch, freeze, per-thread stack", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_continue debug_evaluate debug_get_threads debug_start debug_stop "
            + "debug_wait_for_break startup_project_set thread_get_callstack thread_set_frozen thread_switch",
        VerifiedBy = typeof(FrozenWorkerCheck))]
    public Task ThreadsSwitchFreezePerThreadStack() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["name"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at debugLine in Main (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new DebugGetThreads(),
            expect: "a thread named ${fx.workerThread} and the main thread; save their numeric ids as "
                + "${workerThreadId} and ${mainThreadId}",
            check: ["ok", "threads.[?name=${fx.workerThread}].id > 0", "threads.[?isCurrent=true].id > 0"],
            capture:
            [
                "workerThreadId",
                "mainThreadId",
                "workerThreadId=threads.[?name=${fx.workerThread}].id",
                "mainThreadId=threads.[?isCurrent=true].id"
            ]);

        await test.Call(
            new ThreadGetCallstack("${workerThreadId}"),
            expect: "the worker's stack: QaConsole.Program.Worker (Sleep at workerLine)",
            check:
            [
                "ok",
                "thread.name == ${fx.workerThread}",
                """frames has {"function":"QaConsole.Program.Worker"}"""
            ]);

        await test.Call(
            new ThreadSwitch("${workerThreadId}"),
            expect: "current thread is the worker",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ThreadSwitch("${mainThreadId}"),
            expect: "back on the main thread (its id from debug_get_threads)",
            check: ["ok", "$ == true"]);

        await test.Call(
            new DebugEvaluate(
                "QaConsole.Program.WorkerCount",
                expectedStopId: "${stopId}",
                expectedGeneration: "${generation}"),
            expect: "a number; save it as ${w1}",
            check: ["ok", """expression.["QaConsole.Program.WorkerCount"] =~ ^\d+$"""],
            capture: ["w1", """w1=expression.["QaConsole.Program.WorkerCount"]"""]);

        await test.Call(
            new ThreadSetFrozen("${workerThreadId}", frozen: true),
            expect: "frozen",
            check: ["ok", "$ == true"]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at the next hit (i = 1)",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the next debugLine hit (about 100 ms later, i = 1)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugEvaluate(
                "QaConsole.Program.WorkerCount",
                expectedStopId: "${stopId}",
                expectedGeneration: "${generation}"),
            expect: "equal to ${w1}: the frozen worker made no progress",
            check: ["ok", """expression.["QaConsole.Program.WorkerCount"] == ${w1}"""]);

        await test.Call(
            new ThreadSetFrozen("${workerThreadId}", frozen: false),
            expect: "thawed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new DebugContinue(),
            expect: "stopped at the next hit (i = 2)",
            check: ["ok", "outcome == stopped", "location =~ ^${fx.program}:${fx.debugLine}:"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 30),
            expect: "the next hit (i = 2)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new DebugEvaluate(
                "QaConsole.Program.WorkerCount",
                expectedStopId: "${stopId}",
                expectedGeneration: "${generation}"),
            expect: "greater than ${w1}: the thawed worker runs again",
            check: ["ok", """expression.["QaConsole.Program.WorkerCount"] > ${w1}"""]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>All fixture threads appear.</summary>
    [QaCase("S12-006", "Parallel stacks and parallel watch", Priority.P1, Fixture.Console,
        Tools = "breakpoint_set debug_start debug_stop debug_wait_for_break parallel_stacks parallel_watch "
            + "startup_project_set watch_add watch_remove")]
    public Task ParallelStacksAndParallelWatch() => Run(async test =>
    {
        await test.Call(
            new StartupProjectSet("${fx.consoleProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
            expect: "bound",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["name"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at debugLine in Main (i = 0)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.debugLine}:"
            ],
            capture: ["stopId", "generation", "processId"]);

        await test.Call(
            new ParallelStacks(),
            expect: "grouped stacks for all threads",
            check: ["ok", "#threads >= 2", "$text ~ QaConsole.Program.Main", "$text ~ QaConsole.Program.Worker"]);

        await test.Call(
            new ParallelWatch(),
            expect: "no expression is watched yet, so an empty object",
            check: ["ok", "$ == {}"]);

        foreach (var expression in new[] { "items.Count", "name" })
        {
            await test.Call(
                new WatchAdd(expression, expectedStopId: "${stopId}", expectedGeneration: "${generation}"),
                expect: "added",
                check: ["ok"]);
        }

        await test.Call(
            new ParallelWatch(),
            expect: "both expressions with the values the source gives them",
            check: ["ok", "#$ == 2", """$.["items.Count"] == 5""", "$.name ~ qa-fixture"]);

        await test.Call(
            new WatchRemove("items.Count"),
            expect: "removed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new ParallelWatch(),
            expect: "only the other expression is left",
            check: ["ok", "#$ == 1", "$.name ~ qa-fixture"]);

        await test.Call(
            new WatchRemove("name"),
            expect: "removed",
            check: ["ok", "$ == true"]);

        await test.Call(
            new DebugStop(),
            expect: "design mode",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
