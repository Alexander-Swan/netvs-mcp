using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S10_UnitTests;

/// <summary>Discovering and running tests.</summary>
public sealed class TestRunTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Pages concatenate to the full result set without duplicates.</summary>
    /// <remarks>Verified by: TRX from dotnet test.</remarks>
    [QaCase("S10-DT01", "Test result paging is complete", Priority.P1, Fixture.Tests,
        Tools = "test_results_page test_run_and_get_results", VerifiedBy = typeof(PagedTestsCheck))]
    public Task TestResultPagingIsComplete() => Run(async test =>
    {
        await test.Call(
            new TestRunAndGetResults("${fx.testsProject}"),
            check: ["ok", "totalResults == 5"],
            capture: ["runId"]);

        await test.Call(
            new TestResultsPage("${runId}", offset: 0, maxItems: 1),
            check: ["ok", "#results == 1"],
            capture: ["page1=results.*.name"]);

        await test.Call(
            new TestResultsPage("${runId}", offset: 1, maxItems: 100),
            check: ["ok", "#results == 4", "results.all*.name notin ${page1}", "..hasMore != true"]);
    });

    /// <summary>Counts and failure messages match dotnet test.</summary>
    /// <remarks>Verified by: dotnet test TRX.</remarks>
    [QaCase("S10-001", "Discover and run all tests", Priority.P0, Fixture.Tests,
        Tools = "test_discover test_results_page test_run_and_get_results", VerifiedBy = typeof(TestRunnerCheck))]
    public Task DiscoverAndRunAllTests() => Run(async test =>
    {
        await test.Call(
            new TestDiscover("${fx.testsProject}"),
            expect: "expected test names",
            check:
            [
                "ok",
                """tests has {"name":"QaTests.CalculatorTests.PassingAdd"}""",
                """tests has {"name":"QaTests.CalculatorTests.PassingConcat"}""",
                """tests has {"name":"QaTests.CalculatorTests.FailingFixed"}""",
                """tests has {"name":"QaTests.CalculatorTests.SkippedFixed"}""",
                "tests ~ PassingAddTheory("]);

        await test.Call(
            new TestRunAndGetResults("${fx.testsProject}"),
            expect: "pass/fail/skip counts",
            check:
            [
                "ok",
                "outcome == testsFailed",
                "totalResults == 5",
                "counts.passed == 3",
                "counts.failed == 1",
                "counts.skipped == 1",
                """failures has {"name":"QaTests.CalculatorTests.FailingFixed"}""",
                "failures ~ qa-expected-failure"],
            capture: ["runId"]);

        await test.Call(
            new TestResultsPage("${runId}", offset: 0, maxItems: 2),
            expect: "first page",
            check: ["ok", "#results == 2"],
            capture: ["page1=results.*.name"]);

        await test.Call(
            new TestResultsPage("${runId}", offset: 2, maxItems: 100),
            expect: "rest without overlap",
            check: ["ok", "#results == 3", "results.all*.testId exists", "results.all*.name notin ${page1}"]);
    });

    /// <summary>An empty filter is not a passing run.</summary>
    [QaCase("S10-002", "Filtered and empty-filter runs", Priority.P1, Fixture.Tests,
        Tools = "test_run test_run_and_get_results")]
    public Task FilteredAndEmptyFilterRuns() => Run(async test =>
    {
        await test.Call(
            new TestRunAndGetResults("${fx.testsProject}", "FullyQualifiedName~Passing"),
            expect: "the batch of matching methods: passed 3 (PassingAdd, PassingConcat, PassingAddTheory), failed 0, "
                + "skipped 0",
            check:
            [
                "ok",
                "outcome == completed",
                "counts.passed == 3",
                "counts.failed == 0",
                "counts.skipped == 0",
                "totalResults == 3"
            ]);

        await test.Call(
            new TestRun("${fx.testsProject}", "FullyQualifiedName=${fx.testName}"),
            expect: "the single case passed",
            check: ["ok", "name == ${fx.testName}", "outcome == Passed"]);

        await test.Call(
            new TestRun("${fx.testsProject}", "FullyQualifiedName~Passing"),
            expect: "invalid_request: test_run takes one exact FullyQualifiedName= selector; nothing ran",
            check: ["err:invalid_request", "$text ~ exact FullyQualifiedName"]);

        await test.Call(
            new TestRunAndGetResults("${fx.testsProject}", "Name=NoSuchTest"),
            expect: "zero executed, not reported as passed",
            check: ["ok", "outcome == noTests", "totalResults == 0", "counts.passed == 0"]);
    });

    /// <summary>Unknown ids are rejected.</summary>
    [QaCase("S10-005", "Stale run id", Priority.P1, Fixture.Tests, Tools = "test_coverage_results test_results_page")]
    public Task StaleRunId() => Run(async test =>
    {
        await test.Call(
            new TestResultsPage("missing-run"),
            expect: "unknown run",
            check: ["err:history_unavailable"]);

        await test.Call(
            new TestCoverageResults("missing-run"),
            expect: "unknown run",
            check: ["err", "$text ~ missing-run"]);
    });

    /// <summary>Discovery works when the OS/VS language is not English.</summary>
    [QaCase("S10-006", "Localized dotnet test output is parsed", Priority.P1, Fixture.Locale, Tools = "test_discover")]
    public Task LocalizedDotnetTestOutputIsParsed() => Run(async test =>
    {
        await test.Call(
            new TestDiscover("${fx.testsProject}"),
            expect: "tests found under a non-English Windows display language",
            check:
            [
                "ok",
                """tests has {"name":"QaTests.CalculatorTests.PassingAdd"}""",
                """tests has {"name":"QaTests.CalculatorTests.PassingConcat"}""",
                """tests has {"name":"QaTests.CalculatorTests.FailingFixed"}""",
                """tests has {"name":"QaTests.CalculatorTests.SkippedFixed"}""",
                "tests ~ PassingAddTheory("]);
    });

    /// <summary>Discovery works with a non-English Windows display language.</summary>
    /// <remarks>Verified by: dotnet test --list-tests.</remarks>
    [DependsOnLanguage]
    [QaCase("REG-013", "Test discovery under a non-English OS language", Priority.P0, Fixture.Locale,
        Tools = "test_discover", VerifiedBy = typeof(LocalizedTestsCheck), Suite = "S10")]
    public Task TestDiscoveryUnderANonEnglishOSLanguage() => Run(async test =>
    {
        await test.Call(
            new TestDiscover("${fx.testsProject}"),
            expect: "tests found",
            check:
            [
                "ok",
                """tests has {"name":"QaTests.CalculatorTests.PassingAdd"}""",
                """tests has {"name":"QaTests.CalculatorTests.PassingConcat"}""",
                """tests has {"name":"QaTests.CalculatorTests.FailingFixed"}""",
                """tests has {"name":"QaTests.CalculatorTests.SkippedFixed"}""",
                "tests ~ PassingAddTheory("]);
    });
}
