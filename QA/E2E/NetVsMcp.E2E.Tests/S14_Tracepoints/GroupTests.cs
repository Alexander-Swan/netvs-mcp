using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Groups, dependencies and points on the same line.</summary>
public sealed class GroupTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section D row D03.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-D03", "Group operations", Priority.P1, Fixture.Tracepoints,
        Tools = "breakpoint_group_enable breakpoint_group_list debug_start debug_status startup_project_set "
            + "tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task GroupOperations() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "{i}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointGroupEnable("${case.group}", enabled: false),
            expect: "2 disabled",
            check: ["ok", "matched == 2", "updated == 2"]);

        await test.Call(
            new BreakpointGroupList(groupName: "${case.group}"),
            expect: "2 points, disabled",
            check: ["ok", """#["${case.group}"] == 2""", """["${case.group}"].all*.enabled == false"""]);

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
            expect: "no records while disabled",
            check: ["ok", "#records == 0"],
            capture: ["nextSequence"]);

        await test.Call(
            new BreakpointGroupEnable("${case.group}", enabled: true),
            expect: "2 enabled",
            check: ["ok", "matched == 2", "updated == 2"]);

        await test.Gate.Run("run 5");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "10 records, from the second batch only",
            check: ["ok", "#records == 10"]);

        await test.Step(
            "compare with the independent record: the records' tokens are the second batch's",
            () => test.Traces.EveryVisitTwice(batch: 1));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section D row D04.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-D04", "Colocated stopping and continuing points", Priority.P1, Fixture.Tracepoints,
        Tools = "breakpoint_group_remove breakpoint_list breakpoint_set debug_start debug_status startup_project_set "
            + "tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ColocatedStoppingAndContinuingPoints() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.tpLine}", groupName: "${case.group}"),
            expect: "stopping breakpoint created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "x", groupName: "${case.group}"),
            expect: "the documented overlap outcome for a stopping and a continuing point at one location (reported "
                + "as overlapping/ambiguous, or collectionError); no silent second point",
            check: ["err", "$text =~ (?i)(overlap|ambiguous|already|existing|stopping)"]);

        await test.Call(
            new BreakpointList(),
            expect: "the location's points exactly as the outcome above says",
            check: ["ok", "#$ == 1", "$.[0].continueAfterAction !exists"]);

        await test.Call(
            new BreakpointGroupRemove("${case.group}"),
            expect: "the case's overlapping points removed: none left at the location",
            check: ["ok", "$ == 1"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{i}", groupName: "${case.group}"),
            expect: "one continuing point at the location",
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
            new DebugStatus(),
            expect: "running: no stop at the location",
            check: ["ok", "mode == dbgRunMode"]);

        await test.Step(
            "compare with the independent record: one record per visit token",
            () => test.Traces.OnePerVisit());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section D row D05.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [DependsOnLanguage]
    [QaCase("S14-D05", "Native dependencies", Priority.P2, Fixture.Tracepoints,
        Tools = "breakpoint_list breakpoint_set debug_continue debug_start debug_status debug_wait_for_break "
            + "startup_project_set tracepoint_data tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task NativeDependencies() => Run(async test =>
    {
        await test.Call(
            new BreakpointSet("${fx.program}", "${fx.tpLine2}", condition: "i == 2", groupName: "${case.group}"),
            expect: "the stopping prerequisite on tpLine2; save its name as ${prereq}",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["prereq", "prereq=$"]);

        await test.Call(
            new BreakpointSet(
                "${fx.program}",
                "${fx.tpLine}",
                actionMessage: "dep {i}",
                continueAfterAction: true,
                dependsOnBreakpointName: "${prereq}",
                groupName: "${case.group}"),
            expect: "a continuing (collecting) dependent on tpLine, bound",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpExitLine}", "x", groupName: "${case.group}"),
            expect: "a continuing tracepoint; save its name as ${tpName}",
            check: ["ok", @"$ =~ ${run.line} \d+"],
            capture: ["tpName", "tpName=$"]);

        await test.Call(
            new BreakpointSet(
                "${fx.program}",
                "${fx.tpThreadLine}",
                dependsOnBreakpointName: "${tpName}",
                groupName: "${case.group}"),
            expect: "rejected: a non-stopping tracepoint cannot be a prerequisite; nothing created at tpThreadLine",
            check: ["err", "$text =~ (?i)(prerequisite|stopping|tracepoint|depend)"]);

        await test.Call(
            new TracepointRemove("${tpName}"),
            expect: "removed before launch, so its exit hit cannot add records to the group",
            check: ["ok", "removed == 1"]);

        await test.Call(
            new BreakpointList(),
            expect: "the dependent: dependsOnBreakpointName ${prereq}, dependencyEnforced true",
            check: ["ok", "$.[?dependsOnBreakpointName=${prereq}].dependencyEnforced == true", "#$ == 2"]);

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
            "append the line `run 5` to ${fx.gate}",
            () => test.Gate.Send("run 5"));

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at the prerequisite (tpLine2, i = 2)",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.tpLine2}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "0 records: the dependent collected nothing for i = 0..2 (unmet: tpLine runs before tpLine2 in "
                + "each visit)",
            check: ["ok", "#records == 0"],
            capture: ["nextSequence"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Step(
            "wait for the batch's `batch-end` record in ${fx.oracleGlob}",
            () => test.Gate.BatchEnds());

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "exactly 2 records, `dep 3` and `dep 4`: collection started after the prerequisite was hit (met)",
            check: ["ok", "#records == 2"]);

        await test.Step(
            "compare with the independent record: the 2 records' tokens are the batch's visits i = 3 and 4",
            () => test.Traces.OnlyAfterPrerequisite());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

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
            "append the line `run 5` to ${fx.gate}",
            () => test.Gate.Send("run 5"));

        await test.Call(
            new DebugWaitForBreak(timeoutSeconds: 60),
            expect: "stopped at the prerequisite again (i = 2) in the new debug session",
            check:
            [
                "ok",
                "..outcome == stopped",
                "..breakReason == breakpoint",
                "..stopId exists",
                "..frames.[0].location =~ ^${fx.program}:${fx.tpLine2}:"
            ],
            capture: ["stopId", "generation"]);

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "still exactly the 2 earlier records: in the new session the dependent was unmet again for i = "
                + "0..2 (reset)",
            check: ["ok", "#records == 2"]);

        await test.Call(
            new DebugContinue(timeoutSeconds: 0),
            expect: "running",
            check: ["ok", "..outcome == running"]);

        await test.Step(
            "wait for the batch's `batch-end` record",
            () => test.Gate.BatchEnds());

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "4 records: the earlier 2, then `dep 3` and `dep 4` of this session",
            check:
            [
                "ok",
                "#records == 4",
                "records.[0].message == dep 3",
                "records.[1].message == dep 4",
                "records.[2].message == dep 3",
                "records.[3].message == dep 4"
            ]);

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section D row D06.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-D06", "Legacy action breakpoints", Priority.P2, Fixture.Tracepoints,
        Tools = "breakpoint_set debug_start debug_status startup_project_set tracepoint_data",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task LegacyActionBreakpoints() => Run(async test =>
    {
        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "0 records: nothing retained from an earlier run of this case (cleanup clears the group)",
            check: ["ok", "#records == 0"]);

        await test.Call(
            new BreakpointSet(
                "${fx.program}",
                "${fx.tpLine}",
                action: "log",
                actionMessage: "{i}",
                continueAfterAction: true,
                groupName: "${case.group}"),
            expect: "collected like a tracepoint",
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
            new DebugStatus(),
            expect: "running; no stop",
            check: ["ok", "mode == dbgRunMode"]);

        await test.Step(
            "compare with the independent record: i = 0..9",
            () => test.Traces.OnePerVisit());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
