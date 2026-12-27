using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Enabling, conditions and hit counts.</summary>
public sealed class ConditionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section D row D01.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-D01", "Enable/disable and conditions", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task EnableDisableAndConditions() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "{i}",
                groupName: "${case.group}",
                condition: "i % 2 == 0"),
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
            expect: "5 records",
            check: ["ok", "#records == 5"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: exactly i = 0, 2, 4, 6, 8",
            () => test.Traces.OnlyVisits(i => i % 2 == 0));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section D row D02.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-D02", "Hit-count modes", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task HitCountModes() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "{i}",
                groupName: "${case.group}",
                hitCount: 3,
                hitCountType: "multiple"),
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
            expect: "3 records",
            check: ["ok", "#records == 3"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: exactly i = 2, 5, 8 (hits 3, 6, 9)",
            () => test.Traces.OnlyVisits(i => (i + 1) % 3 == 0));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
