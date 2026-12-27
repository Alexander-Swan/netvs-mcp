using NetVsMcp.E2E.Infrastructure.Tools;
using System.Runtime.CompilerServices;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>What several test classes of this area need.</summary>
public abstract class AgentSuite(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>One round shows that a workflow works. Repeating it takes the long option.</summary>
    private protected static int Rounds => RunSettings.LongEnabled ? 3 : 1;

    private protected const string OtherDocument = "QaConsole/Data/LfNoBom.txt";

    /// <summary>Runs a workflow. Every round has to end in the state before the first one.</summary>
    private protected Task InRounds(
        Func<ContractSteps, int, Task> round,
        [CallerMemberName] string method = "",
        int? rounds = null) =>
        Contract(test => RepeatAsync(test, rounds ?? Rounds, number => round(test, number)), method);

    internal static async Task RepeatAsync(ContractSteps test, int rounds, Func<int, Task> round)
    {
        // What an earlier case left behind is not this workflow's doing.
        await test.Run.CloseSecondInstanceAsync();
        await test.Run.Cleanup.RunAsync(test.Group);
        var before = await StateAsync(test);

        for (var number = 1; number <= rounds; number++)
        {
            await round(number);
            var after = await StateAsync(test);
            test.Check(after == before, $"Round {number} ended in the state before round 1, {before}: {after}");
        }
    }

    private static async Task<string> StateAsync(ContractSteps test) => JsonValue.Text(Json.From(new
    {
        breakpoints = await test.Ok(new BreakpointList()),
        pendingEdits = await test.Ok(new EditListPending()),
        mode = await test.Ok(new DebugGetMode()),
        documents = await test.Ok(new DocumentList()),
        startup = await test.Ok(new StartupProjectGet()),
        sessions = (await test.Run.ListSessionsAsync()).Require("vs_list_sessions").Items()
            .Select(session => session.GetString("sessionId"))
            .Order(StringComparer.Ordinal),
    }));

    private protected static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new StepFailedException(message);
        }
    }
}
