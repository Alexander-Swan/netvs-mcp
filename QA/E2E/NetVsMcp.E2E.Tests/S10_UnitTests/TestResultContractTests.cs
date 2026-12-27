using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S10_UnitTests;

/// <summary>Results of command-line runs and debugging of their host. In the contract solution.</summary>
public sealed class TestResultContractTests(RunFixture fixture) : UnitTestSuite(fixture)
{
    [QaCase("S10-C004", "Testing: CLI runs retain parameterized identities failure evidence and older pages",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_snapshot solution_add_project test_discover test_results_page test_run "
            + "test_run_and_get_results vs_events")]
    public Task CLIRunsRetainParameterizedIdentitiesFailureEvidenceAndOlderPages() => Contract(async test =>
    {
        var folder = await AddProject(test, "AutomationTests");
        var testFile = Path.Combine(folder, "FixtureTests.cs");
        var project = new { projectName = "AutomationTests" };
        Task<object?> RunTests(string filter) => test.Ok(new TestRunAndGetResults(filter: filter).With(project));

        test.Check(
            (await test.Ok(new TestDiscover().With(project))).Items("tests").Count == 4,
            "CLI discovery did not identify the four controlled cases.");

        var single = await test.Ok(new TestRun(filter: "FullyQualifiedName=" + Passing).With(project));

        test.Check(
            single.GetString("outcome") == "Passed" && single.GetString("name")!.EndsWith("PassingCase"),
            "Single test run did not return one passing row.");

        var before = await test.EventCursor();
        var run = await RunTests("Category!=IntentionalFailure");

        test.Check(
            run.GetString("outcome") == "completed"
                && run.GetInteger("runnerExitCode") == 0
                && run.GetInteger("totalResults") == 3,
            "Passing/parameterized fixture run did not complete.");

        var first = await AllPages(test, run);

        test.Check(
            first.Count == 3 && Names(first).Distinct().Count() == 3,
            "Parameterized cases do not have distinct result identities.");

        var second = await AllPages(test, await RunTests("Category!=IntentionalFailure"));

        test.Check(
            Names(first).SequenceEqual(Names(second)) && (await AllPages(test, run)).Count == 3,
            "A newer run replaced older results or changed stable case fingerprints.");

        var failed = await RunTests("Category=IntentionalFailure");

        test.Check(
            failed.GetString("outcome") == "testsFailed" && failed.GetInteger("runnerExitCode") == 1,
            "Test failure was mislabeled as runner unavailability.");

        var failure = (await AllPages(test, failed))[0];

        test.Check(
            failure.GetString("outcome") == "Failed"
                && failure.GetString("testId") is { Length: > 0 }
                && failure.GetString("stackTrace")?.Contains("FixtureTests.cs") == true,
            "Structured failure identity/stack evidence is missing.");

        var missing = await RunTests("FullyQualifiedName~DefinitelyMissingFixtureCase");

        test.Check(
            missing.GetString("outcome") == "noTests" && missing.GetInteger("totalResults") == 0,
            "No matching tests were reported as a passing run.");

        await File.WriteAllTextAsync(
            testFile,
            "#error ControlledRunnerFailure\r\n" + await SharedFile.ReadAllTextAsync(testFile));

        var runner = await RunTests("Category!=IntentionalFailure");

        test.Check(
            runner.GetString("outcome") == "runnerFailed"
                && runner.GetInteger("runnerExitCode") != 0
                && runner.GetInteger("totalResults") == 0,
            "Runner/build failure was confused with a failed test case.");

        var published = await test.Ok(
            new VsEvents(before.RequiredText("epoch"), before.RequiredNumber("watermark"), timeoutSeconds: 5));

        var events = published.Items("events");

        test.Check(
            events.Count(entry =>
                entry.Is("test.completed") && entry.GetString("operationId") == run.GetString("runId")) == 1,
            "Pushed test completion did not match the retained run.");

        var unknown = await test.Try(new TestResultsPage("not-a-captured-run"));

        test.Check(
            !unknown.Succeeded && unknown.ErrorCode == "history_unavailable",
            "Unknown result history did not return an explicit recovery error.");
    });

    [QaCase("S10-C005", "Testing: debug attach owns the exact runner host and preserves an occupied session",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_group_remove breakpoint_set debug_continue debug_status debug_stop debug_wait_for_break "
            + "process_list_debugged test_debug test_run_and_get_results")]
    public Task DebugAttachOwnsTheExactRunnerHostAndPreservesAnOccupiedSession() => Contract(async test =>
    {
        var documentPath = Path.Combine(await AddProject(test, "AutomationTests"), "FixtureTests.cs");
        var project = new { projectName = "AutomationTests" };
        // Builds the project, because the debug run below does not.
        await test.Ok(new TestRunAndGetResults(filter: "Category!=IntentionalFailure").With(project));

        await test.Ok(
            new BreakpointSet(
                documentPath,
                LineOf(await SharedFile.ReadAllTextAsync(documentPath), "FAILURE_LOCATION"),
                groupName: test.Group));

        var debug = await test.Ok(
            new TestDebug(
                framework: "net10.0",
                filter: "Category=IntentionalFailure",
                noBuild: true,
                attachTimeoutSeconds: 45).With(project));

        test.Check(
            debug.GetString("outcome") == "attached",
            $"Verified testhost attach failed: {debug.Get("message")}");

        var wait = new { timeoutSeconds = 30, include = new[] { "callStack" } };
        var observed = await test.Try(new DebugWaitForBreak().With(wait));
        test.Check(observed.Succeeded, $"Owned test pause inspection failed: {observed.Short()}");

        if (IsHostEntry(observed.Value) && !observed.Value.IsTrue("timedOut"))
        {
            await test.Ok(new DebugContinue());
            observed = await test.Try(new DebugWaitForBreak().With(wait));
            test.Check(observed.Succeeded, $"Intended test-method pause inspection failed: {observed.Short()}");
        }

        var paused = observed.Value;

        test.Check(
            paused.Get("state").GetString("mode") == "dbgBreakMode"
                && !paused.IsTrue("timedOut")
                && paused.Get("state").GetString("breakReason") == "breakpoint",
            "Owned test did not reach its controlled breakpoint.");

        test.Check(FramesOf(paused, Failing) == 1, "The paused frame does not identify the intended test case.");

        async Task<int> Targets() =>
            (await test.Ok(new ProcessListDebugged())).Items().Count(process =>
                JsonValue.AreEqual(process.Get("id"), debug.Get("processId")));

        test.Check(await Targets() == 1, "Attached target does not match the returned verified host.");

        await test.Refused(
            new TestDebug(framework: "net10.0", filter: "PassingCase").With(project),
            "requires a Visual Studio session in design mode",
            "Test debugging replaced an existing paused target.");

        test.Check(await Targets() == 1, "Rejected test debugging changed the original attached target.");

        await test.Refused(
            new DebugRestart(),
            "attached to a running process",
            "Restart replaced the debugged test by the startup project.");

        test.Check(await Targets() == 1, "The refused restart changed the original attached target.");

        // Some clients send numbers as text.
        await test.Ok(new DebugWaitForBreak().With(new { timeoutSeconds = "1" }));
    });

    /// <summary>Reads a run's results one by one.</summary>
    private static async Task<List<object?>> AllPages(ContractSteps test, object? run)
    {
        var results = new List<object?>();
        long? offset = 0;

        while (offset is not null)
        {
            var page = await test.Ok(new TestResultsPage(run.RequiredText("runId"), offset, maxItems: 1));
            test.Check(!page.IsTrue("resultsTruncated"), "Result page lost its run identity or evidence.");
            results.AddRange(page.Items("results"));
            offset = page.Get("nextOffset") is null ? null : page.RequiredNumber("nextOffset");
        }

        return results;
    }

    private static IEnumerable<string> Names(List<object?> results) => results
        .Select(result => result.GetString("name")!)
        .Order(StringComparer.Ordinal);
}
