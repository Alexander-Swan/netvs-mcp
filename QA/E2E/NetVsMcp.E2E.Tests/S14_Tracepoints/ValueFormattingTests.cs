using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Texts of values and of failed evaluations.</summary>
public sealed class ValueFormattingTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section B row B07.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-B07", "Empty and very long messages", Priority.P1, Fixture.Tracepoints, Area = "data",
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task EmptyAndVeryLongMessages() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{big64k}", groupName: "${case.group}"),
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
        await test.Gate.Run("run 3");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "3 records, one per visit token",
            check: ["ok", "#records == 3"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: each message holds 65,536 x characters, or reports truncation "
                + "explicitly",
            () => test.Traces.LongTextIsCompleteOrMarked());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>Both stores hold byte-identical text per hit.</summary>
    /// <remarks>Verified by: Independent record file values.</remarks>
    [QaCase("S14-DT01", "Unicode and 64 KiB messages in memory and JSONL", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task UnicodeAnd64KiBMessagesInMemoryAndJSONL() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "{unicodeText} {big64k}",
                "${run.root}/d01.jsonl",
                "${case.group}"),
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "{unicodeText} {big64k}", groupName: "${case.group}"),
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
        await test.Gate.Run("run 3");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "3 memory records",
            check: ["ok", "#records == 3"]);

        await test.Step(
            "compare: d01.jsonl has 3 lines; for each visit token the file and memory messages are byte-identical, "
                + "hold the full unicodeText (including the surrogate pair) and 65,536 x characters, or report "
                + "truncation explicitly",
            () => test.Traces.UnicodeAndLongTextSurvive("d01.jsonl"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section B row B05.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-B05", "ToString, DebuggerDisplay, DateTime, DateTimeOffset", Priority.P0, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task ToStringDebuggerDisplayDateTimeDateTimeOffset() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "{plain} {custom} {display} {when} {whenOff}",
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
            expect: "10 records, one per visit token of the batch, in visit order",
            check: ["ok", "#records == 10"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: Custom<8>, Disp X=9, and the full when/whenOff values (2026-12-31 "
                + "23:59:58, offset +03:00) on every record, including the first",
            () => test.Traces.ObjectValues());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section B row B06.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [DependsOnLanguage]
    [QaCase("S14-B06", "Evaluation errors", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task EvaluationErrors() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "{missing} {nullRef.Length} {throwing}",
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
            expect: "10 records with inline errors and evaluationError",
            check: ["ok", "#records == 10"],
            capture: ["nextSequence"]);

        await test.Step(
            "compare with the independent record: every visit has a record; the program's counters did not change",
            () => test.Traces.ErrorsHaveNoSideEffects());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });

    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section B row B08.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [DependsOnLanguage]
    [QaCase("S14-B08", "Non-English diagnostics and regional formats", Priority.P1, Fixture.Locale,
        Tools = "debug_start debug_status startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task NonEnglishDiagnosticsAndRegionalFormats() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{dbl} {when} {missing}", groupName: "${case.group}"),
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
            "compare with the independent record: dbl and when are formatted as a native tracepoint formats them "
                + "under this /LCID; the {missing} error text is in the VS language",
            () => test.Traces.FormattedAsNative());

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
