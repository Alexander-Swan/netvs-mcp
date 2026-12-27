using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Tracepoints in Visual Basic.</summary>
public sealed class VisualBasicTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.</summary>
    /// <remarks>Verified by: QaVb independent record file (counters and visit tokens).</remarks>
    [QaCase("S14-V01", "VB values and method calls", Priority.P0, Fixture.VisualBasic,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task VBValuesAndMethodCalls() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.vbFile}",
                "${fx.vbLoopLine}",
                "n={name} a={items(1)} f={flag} u={name.ToUpper()} t={token}",
                groupName: "${case.group}"),
            expect: "VB point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.vbProject}"),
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
            """compare with the independent record: for visit i: n="vb<i>", a=i+1, f=(i Mod 2 = 0), u="VB<i>", t is """
                + """the visit token""",
            () => test.Traces.VisualBasicValues());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.</summary>
    /// <remarks>Verified by: QaVb independent record file (counters and visit tokens).</remarks>
    [QaCase("S14-V02", "VB side effect through a function call runs once", Priority.P0, Fixture.VisualBasic,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task VBSideEffectThroughAFunctionCallRunsOnce() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.vbFile}", "${fx.vbLoopLine}", "{Bump()}", groupName: "${case.group}"),
            expect: "VB point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.vbProject}"),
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
            "compare with the independent record: methodCalls +10 for the batch; record values are consecutive",
            () => test.Traces.VisualBasicMethodRunsOnce());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.</summary>
    /// <remarks>Verified by: QaVb independent record file (counters and visit tokens).</remarks>
    [QaCase("S14-V03", "VB DateTimeOffset hand-off", Priority.P0, Fixture.VisualBasic,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task VBDateTimeOffsetHandOff() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.vbFile}", "${fx.vbLoopLine}", "{whenOff}", groupName: "${case.group}"),
            expect: "VB point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.vbProject}"),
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
            "compare with the independent record: every record, including the first, has the full value with offset "
                + "+03:00",
            () => test.Traces.FullDates());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.</summary>
    /// <remarks>Verified by: QaVb independent record file (counters and visit tokens).</remarks>
    [QaCase("S14-V04", "VB R01: side effect with a real call", Priority.P0, Fixture.VisualBasic,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task VBR01SideEffectWithARealCall() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.vbFile}",
                "${fx.vbLoopLine}",
                "{Bump()} {whenOff.ToString()}",
                groupName: "${case.group}"),
            expect: "VB point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.vbProject}"),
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
            "compare with the independent record: methodCalls +10; the first record already has the real string",
            () => test.Traces.VisualBasicStringIsReal());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.</summary>
    /// <remarks>Verified by: QaVb independent record file (counters and visit tokens).</remarks>
    [QaCase("S14-V05", "VB evaluation errors", Priority.P1, Fixture.VisualBasic,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task VBEvaluationErrors() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.vbFile}", "${fx.vbLoopLine}", "{missingSymbol} {name}", groupName: "${case.group}"),
            expect: "VB point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Gate.Create();

        await test.Call(
            new StartupProjectSet("${fx.vbProject}"),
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
            expect: "10 records with an inline error for missingSymbol",
            check: ["ok", "#records == 10"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: the name values are still correct for every visit",
            () => test.Traces.VisualBasicErrorKeepsOtherValues());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
