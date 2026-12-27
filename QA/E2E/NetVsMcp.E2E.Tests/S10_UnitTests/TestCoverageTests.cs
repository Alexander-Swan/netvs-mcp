using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S10_UnitTests;

/// <summary>Coverage runs and their files.</summary>
public sealed class TestCoverageTests(RunFixture fixture) : UnitTestSuite(fixture)
{
    /// <summary>Covered and uncovered lines match the test design.</summary>
    [QaCase("S10-004", "Coverage run, results and file", Priority.P1, Fixture.Tests,
        Tools = "test_coverage_file test_coverage_results test_coverage_run")]
    public Task CoverageRunResultsAndFile() => Run(async test =>
    {
        await test.Call(
            new TestCoverageRun("${fx.testsProject}"),
            expect: "run id",
            check: ["ok", "coverage.outcome == collected", """coverage.files has {"path":"${fx.coveredFile}"}"""],
            capture: ["runId"]);

        await test.Call(
            new TestCoverageResults("${runId}", maxFiles: 10),
            expect: "per-file coverage",
            check:
            [
                "ok",
                "runId == ${runId}",
                """coverage.files has {"path":"${fx.coveredFile}"}""",
                "coverage.files.all*.total >= 1"
            ]);

        await test.Call(
            new TestCoverageFile("${runId}", "${fx.coveredFile}", maxLines: 50),
            expect: "line hits",
            check: ["ok", "path == ${fx.coveredFile}", "totalLines >= 1", "lines.6 >= 1"]);
    });
}
