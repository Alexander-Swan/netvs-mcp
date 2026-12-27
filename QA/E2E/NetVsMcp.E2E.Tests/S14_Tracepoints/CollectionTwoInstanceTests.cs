using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Collection across restarts, sessions and detached programs. With two instances.</summary>
public sealed class CollectionTwoInstanceTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section H row H03.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-H03", "Two sessions with identical names", Priority.P1, Fixture.Multi,
        Tools = "debug_start startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task TwoSessionsWithIdenticalNames() => Run(async test =>
    {
        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "a{i}",
                groupName: "${case.group}",
                session: "${fx.solutionPath}"),
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet(
                "${fx.program}",
                "${fx.tpLine}",
                "b{i}",
                groupName: "${case.group}",
                session: "${fx.second.solutionPath}"),
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}", solutionPath: "${fx.solutionPath}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(solutionPath: "${fx.solutionPath}"),
            check: ["ok", """..outcome in ["running","stopped"]"""]);

        await test.Call(
            new StartupProjectSet("${fx.consoleProject}", solutionPath: "${fx.second.solutionPath}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(solutionPath: "${fx.second.solutionPath}"),
            check: ["ok", """..outcome in ["running","stopped"]"""]);

        await test.Step(
            "wait until both copies' independent record files have their `end` record",
            () => test.Session.ProgramsEnd());

        await test.Call(
            new TracepointData(maxRecords: 500, session: "${fx.solutionPath}", groupName: "${case.group}"),
            expect: "20 a-records only",
            check: ["ok", "#records == 20", @"records.all*.message =~ ^a\d+$"]);

        await test.Call(
            new TracepointData(maxRecords: 500, session: "${fx.second.solutionPath}", groupName: "${case.group}"),
            expect: "20 b-records only",
            check: ["ok", "#records == 20", @"records.all*.message =~ ^b\d+$"]);
    });
}
