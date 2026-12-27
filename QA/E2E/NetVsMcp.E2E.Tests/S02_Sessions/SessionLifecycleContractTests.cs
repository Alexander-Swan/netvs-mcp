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
}
