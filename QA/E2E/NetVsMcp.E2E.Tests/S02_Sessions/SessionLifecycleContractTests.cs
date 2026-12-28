using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S02_Sessions;

/// <summary>Launching, closing and pausing a session. In the contract solution.</summary>
public sealed class SessionLifecycleContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S02-C001", "Automation: pause blocks mutation and preserves read access", Priority.P0, Fixture.Contracts,
        Tools = "document_read document_write session_automation_control")]
    public Task PauseBlocksMutationAndPreservesReadAccess() => Contract(async test =>
    {
        await test.Ok(new SessionAutomationControl(paused: true));

        try
        {
            await test.Ok(new DocumentRead(Scratch));
            var blocked = await test.Try(new DocumentWrite(Scratch, "// must not be written"));

            test.Check(
                !blocked.Succeeded && blocked.ErrorCode == "mutation_conflict",
                "Paused session accepted a mutation.");
        }
        finally
        {
            await test.Ok(new SessionAutomationControl(paused: false));
        }
    });

    [QaCase("S02-C002", "Routing follows a solution that was closed or opened", Priority.P1, Fixture.Contracts,
        Tools = "solution_close solution_info solution_open")]
    public Task RoutingFollowsAClosedOrOpenedSolution() => Contract(async test =>
    {
        var solution = test.PathOf("LiveFixture.slnx");

        for (var round = 1; round <= 5; round++)
        {
            await test.Ok(new SolutionClose());
            var closed = await test.Try(new SolutionInfo(solutionPath: solution));
            await test.Ok(new SolutionOpen(solution));
            var opened = await test.Try(new SolutionInfo(solutionPath: solution));

            test.Check(!closed.Succeeded, $"Round {round}: a call was routed by the path of a closed solution.");

            test.Check(
                opened.Succeeded,
                $"Round {round}: the path of the solution just opened finds no session: {opened.Short()}");
        }
    });
}
