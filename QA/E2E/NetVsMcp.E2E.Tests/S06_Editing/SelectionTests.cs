using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>Reading the selection. In the contract solution.</summary>
public sealed class SelectionTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S06-C015", "Selection: without an open document the error says so", Priority.P2, Fixture.Contracts,
        Tools = "document_open execute_command selection_get")]
    public Task WithoutADocumentTheErrorSaysSo() => Contract(async test =>
    {
        await test.Ok(new DocumentOpen(ContractSteps.Scratch));
        await test.Ok(new SelectionGet());
        await test.Ok(new ExecuteCommand("Window.CloseAllDocuments"));

        await test.Refused(
            new SelectionGet(),
            "No text document is active",
            "selection_get worked without an open document.");
    });
}
