using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Messages the program itself writes for the collector.</summary>
public sealed class HandOffTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section C row C05.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C05", "Hand-off persistence and message edits", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task HandOffPersistenceAndMessageEdits() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{whenOff}", groupName: "${case.group}"),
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
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "5 full whenOff values",
            check: ["ok", "#records == 5", "records.all*.message == {12/31/2026 11:59:58 PM +03:00}"],
            capture: ["nextSequence"]);

        await test.Call(
            new TracepointRemove(groupName: "${case.group}"),
            expect: "removed",
            check: ["ok", "removed == 1"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "10 records: 5 more, i=0..4, collected without hand-off",
            check: ["ok", "#records == 10"]);

        await test.Step(
            "compare with the independent record: one record per visit token of both batches",
            () => test.Traces.EditedMessageAppliesToSecondBatch());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section C row C06.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C06", "Thread attribution of hand-off messages", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ThreadAttributionOfHandOffMessages() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpThreadLine}", "{whenOff} {token}", groupName: "${case.group}"),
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
        await test.Gate.Run("threads 4 25");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "100 records",
            check: ["ok", "#records == 100"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: build token -> osTid from the thread-visit records (and thread name "
                + "-> osTid from thread-start); every record's threadId equals the osTid of its own token's thread; "
                + "each of the 100 tokens appears exactly once",
            () => test.Traces.ThreadsKeepTheirRecords());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section C row C07.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C07", "Unrelated debug output while a hit is pending", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task UnrelatedDebugOutputWhileAHitIsPending() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{whenOff} {token}", groupName: "${case.group}"),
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

        await test.Step(
            "append `noise on` to ${fx.gate}",
            () => test.Gate.Send("noise on"));

        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "10 records, one per visit token of the batch, in visit order",
            check: ["ok", "#records == 10"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: no record contains `qa-noise`; each record's token is its own "
                + "visit's token",
            () => test.Traces.NoForeignOutput());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section C row C08.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C08", "Exit before the hand-off message arrives", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(ExitLineRecordCheck))]
    public Task ExitBeforeTheHandOffMessageArrives() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpExitLine}", "{whenOff}", groupName: "${case.group}"),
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
        await test.Gate.Run("run 1");
        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "1 record with the full value or an evaluationError; never missing",
            check: ["ok", "#records == 1"],
            capture: ["nextSequence"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section C row C09.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C09", "Large mixed batch attribution", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task LargeMixedBatchAttribution() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{token} {whenOff}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "{token} {i}", groupName: "${case.group}"),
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
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "400 records (read every page with afterSequence)",
            check: ["ok", "#records == 400"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: each of the 200 visit tokens appears exactly once per line; i "
                + "matches the token",
            () => test.Traces.BothLinesAreComplete());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Both points of a visit are left to Visual Studio, and each keeps its own text.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C12", "Two handed-off points on one thread", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task TwoHandedOffPointsOnOneThread() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "first {token} {whenOff}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "second {token} {whenOff}", groupName: "${case.group}"),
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
        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "200 records, read after the exit, when a lost hit shows",
            check: ["ok", "#records == 200"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: every visit has both texts, each at its own line",
            () => test.Traces.HandedOffPointsKeepTheirText());
    });

    /// <summary>The message of one point calls a method that has a point of its own.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C13", "Tracepoint inside a called method", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task TracepointInsideACalledMethod() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "outer {token} {Bump()}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpBumpLine}",
                "inner {System.DateTimeOffset.UnixEpoch}",
                groupName: "${case.group}"),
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
        await test.Gate.Run("run 20");
        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "every visit is recorded, read after the exit, when a lost hit shows",
            check: ["ok", "#records >= 20"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: no text is stored under the other point",
            () => test.Traces.CalledPointKeepsItsText());
    });

    /// <summary>No record carries another thread's token.</summary>
    /// <remarks>Verified by: Independent record thread tokens.</remarks>
    [QaCase("REG-004", "Hand-off messages keep their thread", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S14")]
    public Task HandOffMessagesKeepTheirThread() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpThreadLine}", "{whenOff} {token}", groupName: "reg004"),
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
        await test.Gate.Run("threads 4 25");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "reg004"),
            expect: "100 records",
            check: ["ok", "#records == 100"]);

        await test.Step(
            "compare with the independent record: every record's threadId equals the osTid of its own token's "
                + "thread-visit record",
            () => test.Traces.ThreadsKeepTheirRecords());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
