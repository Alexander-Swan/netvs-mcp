using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Creating a tracepoint.</summary>
public sealed class SetupTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section A row A02.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-A02", "Set before start, while running, while paused", Priority.P0, Fixture.Tracepoints,
        Tools = "breakpoint_list debug_break debug_continue debug_start debug_status startup_project_set "
            + "tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task SetBeforeStartWhileRunningWhilePaused() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "i={i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointList(),
            expect: "continuing source point",
            check: ["ok", """$ has {"groupName":"${case.group}","continueAfterAction":true}"""]);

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
            expect: "10 records from the point set before start",
            check: ["ok", "#records == 10"],
            capture: ["nextSequence"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "j={i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "30 records: the first batch's 10 i= records, then 10 i= and 10 j= from the second batch (history "
                + "is cumulative)",
            check: ["ok", "#records == 30"]);

        await test.Call(
            new DebugBreak(),
            expect: "paused",
            check: ["ok", "..breakReason == manualPause"],
            capture: ["stopId"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpExitLine}", "e={count}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "31 records: the 30 above plus one e= record from the point set while paused",
            check: ["ok", "#records == 31"]);

        await test.Step(
            "compare with the independent record: the i= and j= records carry exactly the visit tokens' i values of "
                + "their batches; no user-visible stop happened except debug_break",
            () => test.Traces.SecondPointJoinsInSecondBatch());
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section A row A04.</summary>
    /// <remarks>
    /// Verified by: Independent breakpoint snapshots before/after rejection, removal or the deliberately uncertain
    /// request; no debuggee is run.
    /// </remarks>
    [QaCase("S14-A04", "Invalid message, line and path", Priority.P1, Fixture.Tracepoints,
        Tools = "breakpoint_group_list tracepoint_set", VerifiedBy = typeof(PointsUnchangedCheck))]
    public Task InvalidMessageLineAndPath() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "", groupName: "${case.group}"),
            expect: "rejected",
            check: ["err:invalid_request", "$text ~ message"]);

        await test.Call(
            new TracepointSet("${fx.program}", line: 0, "x", groupName: "${case.group}"),
            expect: "rejected",
            check: ["err", "$text ~ greater than zero"]);

        await test.Call(
            new TracepointSet("", "${fx.tpLine}", "x", groupName: "${case.group}"),
            expect: "rejected",
            check: ["err", "$text ~ path"]);

        await test.Call(
            new BreakpointGroupList(groupName: "${case.group}"),
            expect: "no point was created",
            check: ["ok", "$ == {}"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section A row A05.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-A05", "Group trim and case rules", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task GroupTrimAndCaseRules() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: " MiXeD-${case.group} "),
            expect: "group stored as documented",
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
            new TracepointData(maxRecords: 500, groupName: "mixed-${case.group}"),
            expect: "10 records (trimmed, case-insensitive)",
            check: ["ok", "#records == 10"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "MIXED-${case.group}"),
            expect: "the same 10 records",
            check: ["ok", "#records == 10"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "no records: the suffixed group is a different group",
            check: ["ok", "#records == 0"]);

        await test.Step(
            "compare with the independent record: one record per visit token, i = 0..9",
            () => test.Traces.GroupNamesIgnoreCase());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section A row A06.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-A06", "Repeated creation and duplicate names", Priority.P1, Fixture.Tracepoints,
        Tools = "breakpoint_list debug_start debug_status startup_project_set tracepoint_data tracepoint_remove "
            + "tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task RepeatedCreationAndDuplicateNames() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "x", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "x", groupName: "${case.group}"),
            expect: "the documented overlap outcome: the existing point is reused (its name returned) or the location "
                + "is reported as ambiguous/overlapping; never a second silent point",
            check: [@"$text =~ (?i)(${run.line} \d+|overlap|ambiguous|already)"]);

        await test.Call(
            new BreakpointList(),
            expect: "at most one continuing point at the location, matching the outcome above",
            check:
            [
                "ok",
                "#$.[??location=${fx.program}:${fx.tpLine}:9] <= 1",
                @"$text =~ ^\[(?!.*Program.cs:${fx.tpLine}:.*Program.cs:${fx.tpLine}:)"
            ]);

        await test.Call(
            new TracepointRemove(groupName: "${case.group}"),
            expect: "the overlap removed: no point left at the location",
            check: ["ok", "matched >= 1"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "one point at the location",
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

        await test.Step(
            "compare with the independent record: one record per visit token; no token recorded twice",
            () => test.Traces.OnePerVisit());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
