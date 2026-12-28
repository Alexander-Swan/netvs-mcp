using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Creating a tracepoint. With two instances.</summary>
public sealed class SetupTwoInstanceTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section A row A01.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-A01", "Routing to the explicit session", Priority.P0, Fixture.Multi,
        Tools = "breakpoint_list debug_start startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task RoutingToTheExplicitSession() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "x",
                groupName: "${case.group}",
                session: "${fx.second.solutionPath}"),
            expect: "created in the second session only",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new BreakpointList(solutionPath: "${fx.second.solutionPath}"),
            expect: "the point is listed",
            check: ["ok", "all*.groupName == ${case.group}", "#$ == 1"]);

        await test.Call(
            new BreakpointList(solutionPath: "${fx.solutionPath}"),
            expect: "no such point in the first session (same solution name)",
            check: ["ok", "$text !~ ${case.group}"]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}", solutionPath: "${fx.second.solutionPath}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(solutionPath: "${fx.second.solutionPath}"),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Step(
            "wait until ${fx.consoleOracle} of the second copy has its `end` record",
            () => test.Session.ProgramsEnd());

        await test.Call(
            new TracepointData(maxRecords: 500, session: "${fx.second.solutionPath}", groupName: "${case.group}"),
            expect: "20 records",
            check: ["ok", "#records == 20"]);

        await test.Call(
            new TracepointData(session: "${fx.solutionPath}", groupName: "${case.group}"),
            expect: "no records in the first session",
            check: ["ok", "#records == 0"]);
    });

    [QaCase("S14-C16", "Reply paths belong to the session the call names", Priority.P1, Fixture.Multi,
        Tools = "debug_start startup_project_set tracepoint_data tracepoint_set")]
    public Task ReplyPathsBelongToTheNamedSession() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "x",
                groupName: "${case.group}",
                session: "${fx.second.solutionPath}"),
            check: ["ok"]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}", solutionPath: "${fx.second.solutionPath}"),
            check: ["ok"]);

        await test.Call(
            new DebugStart(solutionPath: "${fx.second.solutionPath}"),
            check: ["ok"]);

        await test.Step(
            "wait until ${fx.consoleOracle} of the second copy has its `end` record",
            () => test.Session.ProgramsEnd());

        await test.Call(
            new TracepointData(maxRecords: 5, session: "${fx.second.solutionPath}", groupName: "${case.group}"),
            expect: "locations relative to the solution of the second session",
            check: ["ok", "#records == 5", @"records.all*.location =~ ^QaConsole/Program\.cs:\d+"]);
    });
}
