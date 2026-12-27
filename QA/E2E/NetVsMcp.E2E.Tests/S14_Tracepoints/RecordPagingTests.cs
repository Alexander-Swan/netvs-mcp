using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Selecting records and reading them in pages.</summary>
public sealed class RecordPagingTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section E row E01.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [DependsOnLanguage]
    [QaCase("S14-E01", "Selectors", Priority.P0, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task Selectors() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["tpName"]);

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
            expect: "10 records, one per visit token of the batch, in visit order",
            check: ["ok", "#records == 10"],
            capture: ["nextSequence"]);

        await test.Call(
            new TracepointData("${tpName}", maxRecords: 500),
            expect: "the same 10 records",
            check: ["ok", "#records == 10"]);

        await test.Call(
            new TracepointData(maxRecords: 500, documentPath: "${fx.program}", line: "${fx.tpLine}"),
            expect: "the same 10 records",
            check: ["ok", "#records == 10"]);

        await test.Step(
            "compare with the independent record: the group, name and location selectors return the same 10 records",
            () => test.Traces.SelectorsAgree());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section E row E02.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-E02", "Paging bounds", Priority.P0, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task PagingBounds() => Run(async test =>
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
        await test.Gate.Run("run 600");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "500 records and nextSequence",
            check: ["ok", "#records == 500", "hasMore == true"],
            capture: ["nextSequence"]);

        await test.Call(
            new TracepointData(maxRecords: 1, groupName: "${case.group}"),
            expect: "1 record",
            check: ["ok", "#records == 1", "hasMore == true"]);

        await test.Call(
            new TracepointData(afterSequence: "${nextSequence}", maxRecords: 500, groupName: "${case.group}"),
            expect: "the remaining 100",
            check: ["ok", "#records == 100", "hasMore != true"]);

        await test.Call(
            new TracepointData(maxRecords: 501, groupName: "${case.group}"),
            expect: "rejected",
            check: ["err:invalid_request", "$text ~ maxRecords"]);

        await test.Call(
            new TracepointData(afterSequence: -1, groupName: "${case.group}"),
            expect: "rejected",
            check: ["err:invalid_request", "$text ~ afterSequence"]);

        await test.Step(
            "compare with the independent record: pages hold every one of the 600 visit tokens exactly once",
            () => test.Traces.PagesAreComplete());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section E row E03.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-E03", "Immutable repeated reads", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ImmutableRepeatedReads() => Run(async test =>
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
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "10 records, one per visit token of the batch, in visit order",
            check: ["ok", "#records == 10"],
            capture: ["nextSequence"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "identical",
            check: ["ok", "#records == 10"]);

        await test.Step(
            "compare with the independent record: a second read returns identical records and sequences",
            () => test.Traces.ReadingAgainChangesNothing());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section E row E04.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-E04", "Cursors across gaps and new hits", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task CursorsAcrossGapsAndNewHits() => Run(async test =>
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
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "10 records, one per visit token of the batch, in visit order",
            check: ["ok", "#records == 10"],
            capture: ["nextSequence"]);

        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(afterSequence: "${nextSequence}", maxRecords: 500, groupName: "${case.group}"),
            expect: "only the 10 newer records",
            check: ["ok", "#records == 10"]);

        await test.Step(
            "compare with the independent record: the newer records carry the second batch's tokens",
            () => test.Traces.OnePerVisit(batch: 1));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
