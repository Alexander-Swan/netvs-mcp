using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Writing the records out on removal.</summary>
public sealed class DumpTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section G row G02.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-G02", "Memory dump on removal", Priority.P0, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task MemoryDumpOnRemoval() => Run(async test =>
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
        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointRemove(groupName: "${case.group}", filePath: "${run.root}/g02.jsonl"),
            expect: "dumpedRecords 10 and throughSequence",
            check: ["ok", "dumpedRecords == 10", "throughSequence > 0"]);

        await test.Step(
            "g02.jsonl has the 10 records i = 0..9; throughSequence equals the last record's sequence",
            () => test.Traces.DumpEndsAtReportedSequence("g02.jsonl"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section G row G03.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-G03", "Mixed memory/file group dump", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task MixedMemoryFileGroupDump() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "m{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "f{i}", "${run.root}/g03-file.jsonl", "${case.group}"),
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
            new TracepointRemove(groupName: "${case.group}", filePath: "${run.root}/g03.jsonl"),
            expect: "dumpedRecords 5",
            check: ["ok", "dumpedRecords == 5"]);

        await test.Step(
            "g03.jsonl has only the 5 memory records m0..m4; g03-file.jsonl has f0..f4 once",
            () => test.Traces.BothFilesHave(("g03.jsonl", "m{i}"), ("g03-file.jsonl", "f{i}")));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section G row G04.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-G04", "Invalid dump destinations", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "breakpoint_group_list tracepoint_remove tracepoint_set", VerifiedBy = typeof(PointKeptCheck))]
    public Task InvalidDumpDestinations() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointRemove(groupName: "${case.group}", filePath: "Z:/no/dir/g04.jsonl"),
            expect: "rejected: the folder does not exist",
            check: ["err:invalid_request", "$text ~ g04.jsonl"]);

        await test.Call(
            new TracepointRemove(groupName: "${case.group}", filePath: "${run.root}"),
            expect: "rejected: a folder is not a file",
            check: ["err:invalid_request", "$text ~ filePath"]);

        await test.Call(
            new BreakpointGroupList(groupName: "${case.group}"),
            expect: "the point is kept",
            check: ["ok", """#["${case.group}"] == 1"""]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section G row G05.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-G05", "Hits during a dump", Priority.P2, Fixture.Tracepoints, Area = "data")]
    public Task HitsDuringADump() => Contract(async test =>
    {
        await UnitTests.Passed(
            test,
            UnitTests.Vsix,
            "TracepointResultsStoreTests",
            "DumpDuringHitsWritesExactlyTheRecordsUpToItsCutoff",
            "CancelledDumpKeepsRecordsAndLeavesNoPartialLine");

        await new TracepointLoad(test).DumpDuringHits();
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section G row G06.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-G06", "Repeated dumps append", Priority.P2, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task RepeatedDumpsAppend() => Run(async test =>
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
            new TracepointRemove(groupName: "${case.group}", filePath: "${run.root}/g06.jsonl"),
            expect: "dumpedRecords 5",
            check: ["ok", "dumpedRecords == 5"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointRemove(groupName: "${case.group}", filePath: "${run.root}/g06.jsonl"),
            expect: "dumpedRecords 10: removal keeps retained history, so the second dump holds the first batch's 5 "
                + "records again plus the 5 new ones",
            check: ["ok", "dumpedRecords == 10"]);

        await test.Step(
            "g06.jsonl has 15 lines: the first dump's 5 lines unchanged, then the second dump's 10 (appended, never "
                + "rewritten); the second dump's sequences are the first batch's followed by the second batch's",
            () => test.Traces.SecondDumpIsAppended("g06.jsonl"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
