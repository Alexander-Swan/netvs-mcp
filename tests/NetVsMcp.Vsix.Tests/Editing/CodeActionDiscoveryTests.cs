using System.Collections.Immutable;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.Text;
using NetVsMcp.Vsix.Capabilities.Editing;

namespace NetVsMcp.Vsix.Tests.Editing;

public class CodeActionDiscoveryTests
{
    [Fact]
    public void EmptyCaretSelectionFindsTheContainingDiagnostic()
    {
        Assert.True(CodeActionDiscovery.Intersects(new TextSpan(38, 3), new TextSpan(38, 0)));
        Assert.True(CodeActionDiscovery.Intersects(new TextSpan(38, 3), new TextSpan(40, 0)));
        Assert.False(CodeActionDiscovery.Intersects(new TextSpan(38, 3), new TextSpan(41, 0)));
    }

    [Fact]
    public void NestedNonInteractiveLeavesRetainTheirOriginalActionObjects()
    {
        var leaf = CodeAction.Create("original fix", _ => Task.FromResult<Solution>(null!));
        var group = CodeAction.Create("fix group", ImmutableArray.Create(leaf), isInlinable: false);
        var actions = CodeActionDiscovery.Flatten(new[] { group }, out var truncated);
        var flattened = Assert.Single(actions);
        Assert.Same(leaf, flattened.Action);
        Assert.Equal("fix group > original fix", flattened.Title);
        Assert.False(truncated);
    }

    [Fact]
    public void NestedLeavesWithTheSameTitleAreDistinguishedByTheirParents()
    {
        CodeAction Leaf(string title) => CodeAction.Create(title, _ => Task.FromResult<Solution>(null!));
        CodeAction Group(string title) => CodeAction.Create(title,
            ImmutableArray.Create(Leaf("and update call sites directly"), Leaf("into new overload")), isInlinable: false);
        var actions = CodeActionDiscovery.Flatten(new[] { Group("Introduce parameter for '123'"), Group("Introduce parameter for all occurrences of '123'"), Leaf("Convert to hex") }, out _);
        Assert.Equal(new[]
        {
            "Introduce parameter for '123' > and update call sites directly",
            "Introduce parameter for '123' > into new overload",
            "Introduce parameter for all occurrences of '123' > and update call sites directly",
            "Introduce parameter for all occurrences of '123' > into new overload",
            "Convert to hex",
        }, actions.Select(action => action.Title));
    }

    [Fact]
    public void ActionListsAreBoundedWithExplicitTruncation()
    {
        var input = Enumerable.Range(0, 150).Select(i => CodeAction.Create(i.ToString(), _ => Task.FromResult<Solution>(null!)));
        Assert.Equal(100, CodeActionDiscovery.Flatten(input, out var truncated).Count);
        Assert.True(truncated);
    }
}
