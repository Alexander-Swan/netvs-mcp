using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S14_Tracepoints;

/// <summary>Tracepoints of a program that writes a lot of debug output of its own.</summary>
public sealed class FloodedOutputTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// The program floods the debug output with lines that look like a tracepoint's text. Every hit still has one
    /// record with its own text, at the point left to Visual Studio and at the one collected directly.
    /// </summary>
    /// <remarks>
    /// Verified by: The program's own record file (counters, tokens per visit and thread); never the collector's own
    /// records.
    /// </remarks>
    [QaCase("S14-C14", "Tracepoints while debug output is flooded", Priority.P1, Fixture.Tracepoints,
        Tools = "debug_start debug_status output_read startup_project_set tracepoint_data tracepoint_set",
        VerifiedBy = typeof(RecordedFactsCheck))]
    public Task TracepointsWhileDebugOutputIsFlooded() => Run(async test =>
    {
        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine}", "{token} {whenOff}", groupName: "${case.group}"),
            expect: "point created",
            check: ["ok", @"$ =~ ${run.line} \d+"]);

        await test.Call(
            new TracepointSet("${fx.program}", "${fx.tpLine2}", "{token} {i}", groupName: "${case.group}"),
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

        await test.Step(
            "append `flood on` to ${fx.gate}",
            () => test.Gate.Send("flood on"));

        await test.Gate.Run("run 100");

        await test.Call(
            new TracepointData(maxRecords: 500, groupName: "${case.group}"),
            expect: "200 records, read while the flood goes on",
            check: ["ok", "#records == 200"],
            capture: ["nextSequence"]);

        await test.Call(
            new OutputRead("Debug", maxChars: 20000),
            expect: "Visual Studio received the flood",
            check: ["ok", "text ~ qa-flood-"]);

        await test.Step(
            "compare with the independent record: at least 50 unrelated lines per visit were written during the batch",
            () => test.Traces.OutputWasFlooded(linesPerVisit: 50));

        await test.Step(
            "compare with the independent record: each of the 100 visit tokens appears exactly once per line, in "
                + "order; no record contains `qa-flood`",
            () => test.Traces.BothLinesAreComplete());

        await test.Step(
            "append `flood off` to ${fx.gate}",
            () => test.Gate.Send("flood off"));

        await test.Gate.Exit();

        await test.Call(
            new DebugStatus(),
            expect: "design mode: the debug session ended with the program",
            check: ["ok", "..mode == dbgDesignMode"]);
    });
}
