using NetVsMcp.E2E.Tests.S20_Agents;

namespace NetVsMcp.E2E.Infrastructure.Tests.ScriptedCases;

/// <summary>A workflow that leaves something behind fails, also when it runs only once.</summary>
public sealed class WorkflowStateTests : OfflineRun
{
    [Theory]
    [InlineData(1)]
    [InlineData(3)]
    public async Task AWorkflowThatLeavesNothingPasses(int rounds) =>
        Assert.Null(await RunCaseAsync(test =>
            AgentSuite.RepeatAsync(new ContractSteps(test), rounds, _ => Task.CompletedTask)));

    [Theory]
    [InlineData(1, 1)]
    [InlineData(2, 3)]
    public async Task ALeftoverFailsTheRoundThatLeftIt(int faultyRound, int rounds)
    {
        var failure = await RunCaseAsync(test => AgentSuite.RepeatAsync(new ContractSteps(test), rounds, number =>
        {
            if (number == faultyRound)
            {
                Studio.Answer("startup_project_get", "\"left over\"");
            }

            return Task.CompletedTask;
        }));

        Assert.Contains($"Round {faultyRound} ended in the state before round 1", failure);
        Assert.Contains("left over", failure);
    }
}
