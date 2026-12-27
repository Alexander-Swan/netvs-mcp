using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Records written to a file.</summary>
public sealed class RecordFileTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F01.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F01", "JSONL shape: camelCase, column, no absolute file",
        Priority.P0, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task JSONLShapeCamelCaseColumnNoAbsoluteFile() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", "${run.root}/f01.jsonl", "${case.group}"),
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
        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "no in-memory records",
            check: ["ok", "#records == 0"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: f01.jsonl has 10 lines that parse; keys camelCase; column present; "
                + "NO `file` key (file records omit the source path; name and line identify the source); no "
                + "null-valued keys; i = 0..9",
            () => test.Traces.FileShape("f01.jsonl"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F02.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F02", "Shared normalized destinations", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task SharedNormalizedDestinations() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "a", "${run.root}/F02.jsonl", "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "b", "${run.root}/./f02.JSONL", "${case.group}"),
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
        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "no in-memory records",
            check: ["ok", "#records == 0"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: one file with 20 complete lines (10 a, 10 b); no interleaved "
                + "partial lines",
            () => test.Traces.SharedFileIsNotTorn("f02.jsonl"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F03.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F03", "File-backed hits are absent from memory", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_data_clear tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task FileBackedHitsAreAbsentFromMemory() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", "${run.root}/f03.jsonl", "${case.group}"),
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
        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "no in-memory records",
            check: ["ok", "#records == 0"],
            capture: ["nextSequence"]);

        await test.Call(
            new TracepointDataClear(groupName: "${case.group}"),
            expect: "nothing to remove; file untouched",
            check: ["ok", "removed == 0"]);

        await test.Step(
            "compare with the independent record: f03.jsonl still has 10 lines after the clear",
            () => test.Traces.FileHasEveryVisit("f03.jsonl"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F04.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F04", "Live tail during writes", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_set", VerifiedBy = typeof(RecordedFactsCheck))]
    public Task LiveTailDuringWrites() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{token}", "${run.root}/f04.jsonl", "${case.group}"),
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
            "append `run 2000` to ${fx.gate}; while it runs, read f04.jsonl at least 5 times",
            () => test.Traces.ReadFileDuringBatch("f04.jsonl", "run 2000"));

        await test.Step(
            "every read returns only complete JSON lines; the final file has the 2000 tokens exactly once",
            () => test.Traces.NoReadWasTorn("f04.jsonl"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F05.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F05", "Invalid destinations", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "breakpoint_group_list tracepoint_set", VerifiedBy = typeof(NoStrayFileCheck))]
    public Task InvalidDestinations() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "x", "relative.jsonl", "${case.group}"),
            expect: "rejected",
            check: ["err:invalid_request", "$text ~ filePath"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "x", "${run.root}", "${case.group}"),
            expect: "directory rejected",
            check: ["err:invalid_request", "$text =~ (?i)(director|filePath)"]);

        await test.Call(
            new BreakpointGroupList(groupName: "${case.group}"),
            expect: "no point was created",
            check: ["ok", "$ == {}"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F06.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F06", "Writer failure and saturation (automated)", Priority.P1, Fixture.Tracepoints, Area = "data")]
    public Task WriterFailureAndSaturationAutomated() =>
        Contract(test => UnitTests.Passed(
            test,
            UnitTests.Vsix,
            "TracepointResultsStoreTests",
            "QueueOverflowReportsIncompleteFileWithoutBlockingProducer",
            "WriteFailureMidRunIsReportedAndTheNextRunWritesAgain",
            "FileCanBeTailedAndFailuresAreReported"));

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section F row F08.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-F08", "Recovery after file failure", Priority.P2, Fixture.Tracepoints, Area = "data")]
    public Task RecoveryAfterFileFailure() =>
        Contract(test => UnitTests.Passed(
            test,
            UnitTests.Vsix,
            "TracepointResultsStoreTests",
            "WriteFailureMidRunIsReportedAndTheNextRunWritesAgain",
            "ConcurrentHitsFlushesAndRestartsDoNotDeadlockOrLoseHitsSilently",
            "ConcurrentFileHitsAreGroupedAndNotRetained"));

    /// <summary>Records carry the breakpoint's column; JSONL keys equal tracepoint_data's.</summary>
    /// <remarks>Verified by: JSONL lines.</remarks>
    [QaCase("REG-017", "Column and camelCase JSONL", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S14")]
    public Task ColumnAndCamelCaseJSONL() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", "${run.root}/reg017.jsonl", "reg017"),
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "{i}", groupName: "reg017"),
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
            new TracepointData(maxRecords: 500, groupName: "reg017"),
            expect: "10 memory records, each with a column",
            check: ["ok", "#records == 10"]);

        await test.Step(
            "compare: reg017.jsonl has 10 lines; their keys are camelCase and equal the memory records' keys except "
                + "the source path, which file records omit (no `file` key); every line carries the column; i = 0..9 "
                + "as in the independent record",
            () => test.Traces.FileMatchesReplyShape("reg017.jsonl"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
