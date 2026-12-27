using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Clearing records and how long they are kept.</summary>
public sealed class RecordRetentionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section E row E06.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-E06", "Old cursors after a partial clear", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_data_clear tracepoint_set",
        VerifiedBy = typeof(SecondBatchOnlyCheck))]
    public Task OldCursorsAfterAPartialClear() => Run(async test =>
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
            new TracepointData(maxRecords: 5, groupName: "${case.group}"),
            expect: "5 records",
            check: ["ok", "#records == 5"],
            capture: ["oldCursor=nextSequence"]);

        await test.Call(
            new TracepointDataClear(groupName: "${case.group}"),
            check: ["ok", "removed == 10"]);

        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(afterSequence: "${oldCursor}", maxRecords: 500, groupName: "${case.group}"),
            expect: "truncated=true; only the second batch's 10 records",
            check: ["ok", "truncated == true", "#records == 10"]);

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section E row E07.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-E07", "History after breakpoint removal", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordsAfterRemovalCheck))]
    public Task HistoryAfterBreakpointRemoval() => Run(async test =>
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
            new TracepointRemove(groupName: "${case.group}"),
            expect: "removed",
            check: ["ok", "removed == 1"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "still the first 5 records; none from the second batch",
            check: ["ok", "#records == 5"],
            capture: ["nextSequence"]);

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section E row E08.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-E08", "Retention beyond default counts", Priority.P2, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task RetentionBeyondDefaultCounts() => Run(async test =>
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
        await test.Gate.Run("run 1200");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "retainedRecords as documented (more than 1100)",
            check: ["ok", "retainedRecords > 1100"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: the retained records are the newest visits",
            () => test.Traces.NewestAreRetained());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section E row E05.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-E05", "Clear by scope", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_data_clear tracepoint_set",
        VerifiedBy = typeof(ScopedClearCheck))]
    public Task ClearByScope() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "{i}", groupName: "${case.group}-other"),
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
            new TracepointDataClear(groupName: "${case.group}"),
            expect: "removed 5",
            check: ["ok", "removed == 5"]);

        await test.Call(
            new TracepointData(groupName: "${case.group}-other"),
            expect: "5 records remain",
            check: ["ok", "#records == 5"]);

        await test.Call(
            new TracepointDataClear(),
            expect: "rejected: needs a scope",
            check: ["err:invalid_request"]);

        await test.Call(
            new TracepointDataClear(all: true),
            expect: "everything cleared in this owned session",
            check: ["ok", "remainingRecords == 0"]);

        await test.Call(
            new TracepointData(groupName: "${case.group}-other"),
            expect: "no records",
            check: ["ok", "#records == 0"]);

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
