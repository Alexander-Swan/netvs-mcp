using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>The file is complete when the program or Visual Studio ends.</summary>
public sealed class FileDrainTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F07.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F07", "File drain on program exit", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task FileDrainOnProgramExit() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{token}", "${run.root}/f07.jsonl", "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.tpProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Gate.WaitReady();
        await test.Gate.Run("run 200");
        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "no in-memory records; collectionStatus waitingForDebugger; no collectionError",
            check: ["ok", "#records == 0"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare: once the program has exited, f07.jsonl has exactly 200 lines, each one complete JSON object "
                + "ending in a newline (no partial last line); its tokens are the independent record's 200 visit "
                + "tokens in order; the file is unchanged 5 s later",
            () => test.Traces.FileHasEveryVisit("f07.jsonl", "\"{token}\"", settleSeconds: 5));
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F09.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F09", "File drain on debug stop", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_stop startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task FileDrainOnDebugStop() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{token}", "${run.root}/f09.jsonl", "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.tpProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Gate.WaitReady();
        await test.Gate.Run("run 200");

        await test.Call(
            new DebugStop(),
            expect: "stopped",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "no in-memory records; collectionStatus waitingForDebugger; no collectionError",
            check: ["ok", "#records == 0"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare: as soon as debug_stop has returned, f09.jsonl has exactly 200 complete lines (no partial last "
                + "line) holding the independent record's 200 visit tokens in order; the file is unchanged 5 s later",
            () => test.Traces.FileHasEveryVisit("f09.jsonl", "\"{token}\"", settleSeconds: 5));
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F10.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F10", "File drain across a debug restart", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_restart debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task FileDrainAcrossADebugRestart() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{token}", "${run.root}/f10.jsonl", "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.tpProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Gate.WaitReady();
        await test.Gate.Run("run 100");

        await test.Call(
            new DebugRestart(),
            expect: "restarted; generation increases",
            check: ["ok", "..generation > ${generation}"],
            capture: ["generation"]);

        await test.Step(
            "wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} with a new PID; only that PID's records "
                + "count from here on",
            () => test.Gate.Ready());

        await test.Gate.Run("run 100");
        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "no in-memory records; no collectionError",
            check: ["ok", "#records == 0"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare: f10.jsonl has exactly 200 complete lines: the first PID's 100 tokens, then the second PID's "
                + "100, each half in order; every line of the first generation precedes the first line of the second; "
                + "generation differs between the halves",
            () => test.Traces.FileSpansTwoRuns("f10.jsonl"));
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F11.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F11", "File drain on Visual Studio shutdown", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start startup_project_set tracepoint_set vs_close_instance",
        VerifiedBy = typeof(RecordedFactsCheck), OwnInstance = true)]
    public Task FileDrainOnVisualStudioShutdown() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{token}", "${run.root}/f11.jsonl", "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ \D${fx.tpLine}\D"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.tpProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "outcome running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"],
            capture: ["generation"]);

        await test.Gate.WaitReady();
        await test.Gate.Run("run 100");

        await test.Call(
            new VsCloseInstance(timeoutSeconds: 10, sessionId: "${ownedSessionId}"),
            expect: "exited, or closePending while Visual Studio asks whether to stop debugging",
            check: ["ok", "..outcome =~ ^(exited|closePending)$"]);

        await test.Step(
            "answer the owned instance's stop-debugging prompt with its first button (Yes) through dialog_list and "
                + "dialog_respond; devenv exits within 60 s and its debuggee ends",
            () => test.Session.InstanceExits());

        await test.Step(
            "compare: after devenv has exited, f11.jsonl has exactly 100 complete lines (no partial last line) "
                + "holding the independent record's 100 visit tokens in order; the file is unchanged 5 s later",
            () => test.Traces.FileHasEveryVisit("f11.jsonl", "\"{token}\"", settleSeconds: 5));
    });
}
