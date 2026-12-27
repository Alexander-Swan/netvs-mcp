using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Collection across restarts, sessions and detached programs.</summary>
public sealed class CollectionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section H row H01.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-H01", "Collection status lifecycle", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_stop startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordLifetimeCheck))]
    public Task CollectionStatusLifecycle() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "collectionStatus waitingForDebugger",
            check: ["ok", "collectionStatus == waitingForDebugger", "#records == 0"],
            capture: ["nextSequence"]);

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
        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "collecting; 10 records, one per visit token of the batch, in visit order",
            check: ["ok", "collectionStatus == collecting", "#records == 10"]);

        await test.Call(
            new DebugStop(),
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "waitingForDebugger again; 10 records kept",
            check: ["ok", "collectionStatus == waitingForDebugger", "#records == 10"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section H row H02.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-H02", "Ten restarts", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task TenRestarts() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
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
        await test.Gate.Run("run 5");

        await test.Step(
            "ten times: debug_restart (each returns restarted with a higher generation), wait for the new PID's "
                + "`ready` record, then `run 5` and wait for its batch-end",
            () => test.Gate.Restart(times: 10, "run 5"));

        await test.Call(
            new DebugStatus(),
            expect: "running; generation is 10 above the first launch's",
            check: ["ok", "mode == dbgRunMode", "generation == ${generation}+10"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "55 records (read every page); sequences strictly increase across generations",
            check: ["ok", "#records == 55"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record files of all 11 PIDs: one record per visit",
            () => test.Traces.EveryProcessIsComplete(processes: 11));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section H row H04.</summary>
    /// <remarks>
    /// Verified by: Independent breakpoint snapshots before/after rejection, removal or the deliberately uncertain
    /// request; no debuggee is run.
    /// </remarks>
    [QaCase("S14-H04", "Disconnect and uncertain retries", Priority.P2, Fixture.Tracepoints,
        Tools = "breakpoint_list tracepoint_set", VerifiedBy = typeof(OnePointAddedCheck))]
    public Task DisconnectAndUncertainRetries() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Step(
            "drop the MCP connection before the response arrives (procedure in the case's ref)",
            () => test.Session.DropConnection());

        await test.Call(
            new BreakpointList(),
            expect: "inspect before retrying tracepoint_set: exactly one point exists",
            check: ["ok", "#$ == 1", "$.[0].groupName == ${case.group}"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section H row H05.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-H05", "Solution and VS reopen", Priority.P2, Fixture.Tracepoints,
        Tools = "debug_start debug_stop solution_close solution_open startup_project_set tracepoint_data "
            + "tracepoint_set",
        VerifiedBy = typeof(RecordsAcrossReopenCheck))]
    public Task SolutionAndVSReopen() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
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
        await test.Gate.Run("run 5");

        await test.Call(
            new DebugStop(),
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new SolutionClose(),
            check: ["ok", "..isOpen == false"]);

        await test.Call(
            new SolutionOpen("${fx.solutionPath}"),
            check: ["ok", "..name == QaTp"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "the 5 records are kept with their sequence numbers: retained data is cleared only by cleanup or "
                + "when VS closes",
            check: ["ok", "collectionStatus == waitingForDebugger", "#records == 5"],
            capture: ["nextSequence"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section H row H06.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-H06", "Attached process detach/terminate", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_attach process_detach tracepoint_data tracepoint_set",
        VerifiedBy = typeof(DetachedProgramCheck))]
    public Task AttachedProcessDetachTerminate() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Step(
            "start QaTp/bin/Debug/net10.0/QaTp.exe P1 outside the debugger, working folder QaTp/; wait for its "
                + "`ready` record and save its PID as ${processId}",
            () => test.Gate.StartOutsideDebugger());

        await test.Call(
            new DebugAttach("${processId}"),
            expect: "attached",
            check: ["ok", "process.id == ${processId}"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "5 records",
            check: ["ok", "#records == 5"],
            capture: ["nextSequence"]);

        await test.Call(
            new ProcessDetach("${processId}"),
            expect: "detached; process keeps running",
            check: ["ok", "$ == true"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "still 5 records",
            check: ["ok", "#records == 5"]);

        await test.Step(
            "append `exit` to ${fx.gate}; the process exits on its own",
            () => test.Gate.EndProgram());
    });

    /// <summary>Status follows the debugging session.</summary>
    /// <remarks>Verified by: tracepoint_data.</remarks>
    [QaCase("REG-018", "Collection status after debug stop", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_stop startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S14")]
    public Task CollectionStatusAfterDebugStop() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "reg018"),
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
        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(groupName: "reg018"),
            expect: "collecting",
            check: ["ok", "collectionStatus == collecting", "#records == 10"]);

        await test.Step(
            "compare with the independent record: 10 records for the 10 visits",
            () => test.Traces.OnePerVisit());

        await test.Call(
            new DebugStop(),
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(groupName: "reg018"),
            expect: "waitingForDebugger; records kept",
            check: ["ok", "collectionStatus == waitingForDebugger", "#records == 10"]);
    });
}
