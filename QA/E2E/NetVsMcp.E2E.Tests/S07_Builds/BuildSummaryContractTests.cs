using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S07_Builds;

/// <summary>A build reports its own result, not an earlier one. In the contract solution.</summary>
public sealed class BuildSummaryContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S07-C001", "Automation: event-correlated build retains completion identity",
        Priority.P0, Fixture.Contracts,
        Tools = "build_and_get_errors debug_snapshot vs_events")]
    public Task EventCorrelatedBuildRetainsCompletionIdentity() => Contract(async test =>
    {
        var before = await test.EventCursor();
        var build = (await test.Ok(new BuildAndGetErrors())).Get("build");

        test.Check(
            build.GetInteger("lastBuildInfo") == 0 && build.GetString("outcome") == "completed",
            "Build did not complete successfully.");

        var buildId = build.GetString("buildId");
        test.Check(!string.IsNullOrWhiteSpace(buildId), "Build identity is missing.");

        var observed = await test.Ok(
            new VsEvents(before.RequiredText("epoch"), before.RequiredNumber("watermark"), timeoutSeconds: 5));

        test.Check(
            observed.Items("events").Count(entry =>
                entry.Is("build.completed") && entry.GetString("operationId") == buildId) == 1,
            "Build completion event does not match the result.");
    });

    [QaCase("S07-C002", "Automation: nonwaiting build is observed through build status without replay",
        Priority.P0, Fixture.Contracts,
        Tools = "build_solution build_status")]
    public Task NonwaitingBuildIsObservedThroughBuildStatusWithoutReplay() => Contract(async test =>
    {
        var first = await test.Ok(new BuildSolution(waitForBuildToFinish: false));
        var buildId = first.GetString("buildId");

        test.Check(
            buildId is { Length: > 0 } && first.GetString("outcome") is "accepted" or "running" or "completed",
            "Build acceptance omitted identity.");

        var completed = await test.WaitFor(
            "same build completion",
            async () =>
                await test.Ok(new BuildStatus()) is var status
                    && status.GetString("buildId") == buildId
                    && status.GetString("outcome") == "completed"
                    ? status
                    : null);

        test.Check(completed.GetString("buildId") == buildId, "Status changed the original build identity.");
    });
}
