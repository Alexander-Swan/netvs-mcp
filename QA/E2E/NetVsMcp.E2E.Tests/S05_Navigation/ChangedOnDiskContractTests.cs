using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>Reading an open document that another program changed. In the contract solution.</summary>
public sealed class ChangedOnDiskContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Before = "class Example { int before; }\r\n";
    private const string After = "class Example { int after; }\r\n";

    [QaCase("S05-C008", "Documents: an open document shows what another program saved", Priority.P0,
        Fixture.Contracts, Tools = "document_open document_read editor_find")]
    public Task AnOpenDocumentShowsWhatAnotherProgramSaved() => Contract(async test =>
    {
        await test.Reset(Before);
        await test.Ok(new DocumentOpen(ContractSteps.Scratch));
        test.Check(await test.Text() == Before, "The document does not have its first text.");

        await File.WriteAllTextAsync(test.PathOf(ContractSteps.Scratch), After);

        await test.WaitFor(
            "the text that another program saved",
            async () => await test.Text() == After ? "read" : null,
            seconds: 15);

        var found = await test.Ok(new EditorFind("after", ContractSteps.Scratch));
        test.Check(found.Items("matches").Count == 1, $"The search reads another text: {Json.Write(found)}");
    });

    [QaCase("S05-C009", "Documents: unsaved changes outlive a change by another program", Priority.P0,
        Fixture.Contracts, Tools = "document_read document_write")]
    public Task UnsavedChangesOutliveAChangeByAnotherProgram() => Contract(async test =>
    {
        const string Unsaved = "class Example { int unsaved; }\r\n";
        var path = test.PathOf(ContractSteps.Scratch);
        await test.Reset(Before);
        await test.Write(ContractSteps.Scratch, Unsaved);
        await File.WriteAllTextAsync(path, After);

        // Long enough for Visual Studio to notice the change.
        await Task.Delay(TimeSpan.FromSeconds(3));

        test.Check(await test.Text() == Unsaved, "The unsaved text was lost.");
        test.Check(await SharedFile.ReadAllTextAsync(path) == After, "Reading changed the file.");
    });
}
