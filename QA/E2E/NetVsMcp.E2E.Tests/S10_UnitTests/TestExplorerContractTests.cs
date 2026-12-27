using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S10_UnitTests;

/// <summary>Visual Studio's own Test Explorer. In the contract solution.</summary>
public sealed class TestExplorerContractTests(RunFixture fixture) : UnitTestSuite(fixture)
{
    private static readonly object Explorer = new { projectName = "ExplorerTests", backend = "test-explorer" };

    [QaCase("S10-C001", "Test Explorer: IDE discovery and exact native selection", Priority.P0, Fixture.Contracts,
        Tools = "build_project package_restore solution_add_project test_discover test_run")]
    public Task IDEDiscoveryAndExactNativeSelection() => Contract(async test =>
    {
        var tests = await Discover(test);

        test.Check(
            new[] { Passing, Failing, "SlowTests.SlowCase" }.All(name =>
                Named(tests, name).GetString("testId") is { Length: > 0 }),
            "Native IDs/FQNs were not returned.");

        var run =
            await test.Ok(new TestRun(filter: "id:" + Named(tests, Passing).GetString("testId")).With(Explorer));

        test.Check(
            run.GetString("outcome") == "Passed" && run.GetString("name") == Passing,
            $"IDE run did not complete: {JsonValue.Text(run)}");

        var parameterized =
            tests.First(candidate => candidate.GetString("fullyQualifiedName")!.Contains("ParameterizedPassingCase"));

        var row = await test.Ok(new TestRun(filter: "id:" + parameterized.GetString("testId")).With(Explorer));

        test.Check(
            row.GetString("outcome") == "Passed" && row.GetString("name") == parameterized.GetString("name"),
            "Native parameterized selection broadened or lost its exact row.");
    });

    [QaCase("S10-C002", "Test Explorer: invalid exact native selection never broadens execution",
        Priority.P0, Fixture.Contracts,
        Tools = "test_run")]
    public Task InvalidExactNativeSelectionNeverBroadensExecution() => Contract(async test =>
    {
        await Discover(test);
        var rejected = await test.Try(new TestRun(filter: "id:not-a-native-case").With(Explorer));

        test.Check(
            !rejected.Succeeded || rejected.Value.GetString("outcome") == "noTests",
            "An unknown native ID unexpectedly ran tests.");
    });

    [QaCase("S10-C003", "Test Explorer: native debugging reaches the selected test breakpoint",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_group_remove breakpoint_set debug_continue debug_status debug_stop debug_wait_for_break "
            + "test_debug test_results_page")]
    public Task NativeDebuggingReachesTheSelectedTestBreakpoint() => Contract(async test =>
    {
        var testId = Named(await Discover(test), Failing).GetString("testId");
        test.Check(testId is { Length: > 0 }, "Native failure case was not discovered.");
        var documentPath = Path.Combine(Folder(test), "FixtureTests.cs");

        await test.Ok(
            new BreakpointSet(
                documentPath,
                LineOf(await SharedFile.ReadAllTextAsync(documentPath), "FAILURE_LOCATION"),
                groupName: test.Group));

        var receipt = await test.Ok(new TestDebug(filter: "id:" + testId).With(Explorer));

        test.Check(
            receipt.GetString("outcome") == "accepted"
                && receipt.GetString("runId") is { Length: > 0 }
                && receipt.Get("testHostProcessId") is null or 0L,
            "Debug handoff did not distinguish acceptance from attachment.");

        await test.WaitFor(
            "IDE debug launch after acceptance",
            async () =>
                await test.Ok(new DebugStatus()) is var status
                    && status.GetString("mode") is "dbgRunMode" or "dbgBreakMode"
                    ? status
                    : null,
            seconds: 45);

        var stack = new { include = new[] { "callStack" }, maxFrames = 20 };
        var pause = await test.Ok(new DebugWaitForBreak(timeoutSeconds: 45).With(stack));

        test.Check(
            pause.Get("state").GetString("mode") == "dbgBreakMode" && pause.Get("callStack") is not null,
            "The accepted debug launch did not reach an inspectable pause.");

        if (IsHostEntry(pause))
        {
            await test.Ok(new DebugContinue());
            pause = await test.Ok(new DebugWaitForBreak(timeoutSeconds: 30).With(stack));
        }

        test.Check(
            !pause.IsTrue("timedOut") && FramesOf(pause, Failing) == 1,
            "IDE debug did not reach the selected test method.");

        await test.Refused(
            new DebugRestart(),
            "This session debugs a test",
            "Restart replaced the debugged test by the startup project.");

        await test.Ok(new BreakpointGroupRemove(test.Group));
        await test.Ok(new DebugContinue(timeoutSeconds: 0));
        string? unexpected = null;

        var result = await test.WaitFor("native debug test result", async () =>
        {
            var status = await test.Ok(new DebugStatus());

            if (status.GetString("mode") == "dbgBreakMode")
            {
                var exception = await test.Ok(new DebugWaitForBreak(timeoutSeconds: 1).With(stack));

                if (status.GetString("breakReason") != "exception" || FramesOf(exception, Failing) != 1)
                {
                    unexpected = JsonValue.Text(status);
                }

                await test.Ok(new DebugContinue(timeoutSeconds: 0));
            }

            return unexpected is not null
                ? new Dictionary<string, object?>()
                : (await test.Ok(new TestResultsPage(receipt.RequiredText("runId")))).Items("results").FirstOrDefault();
        }, seconds: 45);

        test.Check(unexpected is null, $"Unexpected debugger pause after the selected test breakpoint. {unexpected}");

        test.Check(
            result.GetString("outcome") == "Failed"
                && result.GetString("stackTrace")?.Contains("FixtureTests.cs") == true,
            "Debug result lost the test failure evidence.");
    });

    private static async Task<List<object?>> Discover(ContractSteps test)
    {
        await AddProject(test, "ExplorerTests");

        test.Check(
            await test.Ok(new PackageRestore("ExplorerTests")) is true,
            "IDE test project package restore failed.");

        var build = await test.Ok(new BuildProject("ExplorerTests", waitForBuildToFinish: true));
        test.Check(build.GetInteger("lastBuildInfo") == 0, "IDE test project build failed.");

        return await test.WaitFor(
            "native IDE adapter discovery",
            async () =>
                await test.Ok(new TestDiscover().With(Explorer)) is var found
                    && found.GetString("outcome") == "completed"
                    && found.Items("tests").Count >= 5
                    ? found.Items("tests")
                    : null);
    }

    private static object? Named(
        List<object?> tests,
        string name) => tests.FirstOrDefault(test => test.GetString("fullyQualifiedName") == name);
}
