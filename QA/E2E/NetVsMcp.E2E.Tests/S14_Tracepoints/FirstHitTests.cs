using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Values that change type or are refused at first.</summary>
public sealed class FirstHitTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section C row C10.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [DependsOnLanguage]
    [QaCase("S14-C10", "R01: calls refused by the check are recorded from the first hit",
        Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task R01CallsRefusedByTheCheckAreRecordedFromTheFirstHit() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "s={whenOff.ToString()}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine2}",
                "{count++} {whenOff.ToString()}",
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
        await test.Gate.Run("run 10");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "20 records",
            check: ["ok", "#records == 20"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: the first record of each line already has the real string; count "
                + "+10 for the batch",
            () => test.Traces.StringIsRealFromFirstHit());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section C row C11.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C11", "R02: type changes between hits", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task R02TypeChangesBetweenHits() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "value={value}", groupName: "${case.group}"),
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

        await test.Step(
            """compare with the independent record: by i%5: null, i, the full DateTimeOffset, Custom<8>, "text<i>"; """
                + """every DateTimeOffset hit is complete""",
            () => test.Traces.ValueOfChangingType());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Every record, including the first, equals the native VS rendering.</summary>
    /// <remarks>Verified by: Native VS reference run; independent record values.</remarks>
    [QaCase("REG-001", "Refused call is recorded from the first hit", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_remove tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S14")]
    public Task RefusedCallIsRecordedFromTheFirstHit() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "s={whenOff.ToString()}", groupName: "reg001"),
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
            new TracepointData(maxRecords: 500, groupName: "reg001"),
            expect: "10 records; hit 1..10 all show the real value",
            check: ["ok", "#records == 10"]);

        await test.Step(
            "compare with the independent record: one record per visit token; the first record is not an error",
            () => test.Traces.FirstHitIsNoError());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);

        await test.Call(
            new TracepointRemove(groupName: "reg001"),
            check: ["ok", "removed == 1"]);
    });

    /// <summary>Each hit matches the native reference for its own runtime type.</summary>
    /// <remarks>Verified by: Independent record tokens per iteration.</remarks>
    [QaCase("REG-002", "Values whose type changes between hits", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck), Suite = "S14")]
    public Task ValuesWhoseTypeChangesBetweenHits() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "value={value}", groupName: "reg002"),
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
            new TracepointData(maxRecords: 500, groupName: "reg002"),
            expect: "10 records; DateTimeOffset hits in full",
            check: ["ok", "#records == 10"]);

        await test.Step(
            "compare with the independent record: by i%5 the value is null, i, the full DateTimeOffset, Custom<8>, "
                + "\"text<i>\"",
            () => test.Traces.ValueOfChangingType());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
