using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Creating a tracepoint. In the solution with a Unicode path.</summary>
public sealed class SetupPathTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>As specified in QA/specifications/tracepoint-matrix.md section A row A03.</summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [DependsOnLanguage]
    [QaCase("S14-A03", "Path forms and duplicate basenames", Priority.P1, Fixture.Paths,
        Tools = "debug_start startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(UnicodePathRecordsCheck))]
    public Task PathFormsAndDuplicateBasenames() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.unicodeFile}", "${fx.tpLine}", "u={i}", groupName: "${case.group}"),
            expect: "binds the exact file",
            check: ["ok", @"$ =~ \.cs, ${run.line} ${fx.tpLine}\b"]);

        await test.Call(
            new StartupProjectSet("${fx.pathsProject}"),
            expect: "startup project set",
            check: ["ok", "#..projects >= 1"]);

        await test.Call(
            new DebugStart(),
            expect: "running",
            check: ["ok", "..outcome =~ ^(running|stopped)$"]);

        await test.Step(
            "wait for ProjectA to exit (20 lines on its console, about 4 s)",
            () => test.Session.ProgramsEnd());

        await test.Call(
            new TracepointData(maxRecords: 500, documentPath: "${fx.unicodeFile}"),
            expect: "20 records u=0..u=19 whose file is the unicode file",
            check: ["ok", "#records == 20"],
            capture: ["nextSequence"]);

        await test.Call(
            new TracepointData(documentPath: "${fx.sharedB}"),
            expect: "no records for the other project's file",
            check: ["ok", "#records == 0"]);
    });
}
