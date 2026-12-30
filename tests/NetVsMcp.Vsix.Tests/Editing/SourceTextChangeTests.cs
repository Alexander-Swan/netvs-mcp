using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using NetVsMcp.Vsix.Capabilities.Editing;

namespace NetVsMcp.Vsix.Tests.Editing;

public class SourceTextChangeTests
{
    [Fact]
    public async Task ARevertIsAcceptedAfterTheWorkspaceReadTheSameTextAgain()
    {
        using var workspace = new AdhocWorkspace();
        var project = workspace.AddProject("fixture", LanguageNames.CSharp);
        var document = workspace.AddDocument(project.Id, "closed.cs", SourceText.From("old"));
        var other = workspace.AddDocument(project.Id, "other.cs", SourceText.From("other"));
        var before = workspace.CurrentSolution;
        Assert.True(workspace.TryApplyChanges(before.WithDocumentText(document.Id, SourceText.From("new"))));
        var applied = workspace.CurrentSolution;
        var plan = await CodeActionRecoveryPlan.CreateAsync(before, applied, applied, default);
        var key = await WorkspaceActionSnapshot.CaptureAsync(applied, default);
        var undo = await SourceTextChange.CreateAsync(plan.UndoSolution!, plan.OwnedDocuments, default);

        // The file watcher loads the written file: a new version of the workspace with the same text.
        Assert.True(workspace.TryApplyChanges(workspace.CurrentSolution.WithDocumentText(document.Id, SourceText.From("reading"))));
        Assert.True(workspace.TryApplyChanges(workspace.CurrentSolution.WithDocumentText(document.Id, SourceText.From("new"))));
        Assert.Equal(key, await WorkspaceActionSnapshot.CaptureAsync(workspace.CurrentSolution, default));

        Assert.False(workspace.TryApplyChanges(plan.UndoSolution!));
        Assert.True(workspace.TryApplyChanges(undo.ApplyTo(workspace.CurrentSolution)));
        Assert.Equal("old", (await workspace.CurrentSolution.GetDocument(document.Id)!.GetTextAsync()).ToString());
        Assert.Equal("other", (await workspace.CurrentSolution.GetDocument(other.Id)!.GetTextAsync()).ToString());
    }
}
