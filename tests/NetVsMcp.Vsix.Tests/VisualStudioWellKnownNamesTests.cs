using System;
using NetVsMcp.Vsix.Capabilities.Shared;
using Xunit;

namespace NetVsMcp.Vsix.Tests;

// Regression: under a Russian display language "Build" and "Solution Explorer" matched nothing,
// because VS names its panes and tool windows in the display language.
public sealed class VisualStudioWellKnownNamesTests
{
    [Theory]
    [InlineData("Build", "1BD8A850-02D1-11D1-BEE7-00A0C913D1F8")]
    [InlineData("debug", "FC076020-078A-11D1-A7DF-00A0C9110051")]
    [InlineData(" General ", "3C24D581-5591-4884-A571-9FE89915CD64")]
    public void EnglishPaneNamesMapToTheirIdentifiers(string name, string id) =>
        Assert.True(VisualStudioWellKnownNames.SameId("{" + id + "}", VisualStudioWellKnownNames.OutputPane(name)));

    [Theory]
    [InlineData("Solution Explorer", "3AE79031-E1BC-11D0-8F78-00A0C9110057")]
    [InlineData("output", "34E76E81-EE4A-11D0-AE2E-00A0C90FFFC3")]
    [InlineData("Error List", "D78612C7-9962-4B83-95D9-268046DAD23A")]
    public void EnglishToolWindowCaptionsMapToTheirKinds(string caption, string kind) =>
        Assert.True(VisualStudioWellKnownNames.SameId("{" + kind + "}", VisualStudioWellKnownNames.ToolWindow(caption)));

    [Theory]
    [InlineData("Сборка")]
    [InlineData("Обозреватель решений")]
    [InlineData(null)]
    public void OtherNamesHaveNoIdentifier(string? name)
    {
        Assert.Null(VisualStudioWellKnownNames.OutputPane(name));
        Assert.Null(VisualStudioWellKnownNames.ToolWindow(name));
    }

    [Fact]
    public void UnparseableIdentifiersNeverMatch() =>
        Assert.False(VisualStudioWellKnownNames.SameId("not-a-guid", VisualStudioWellKnownNames.OutputPane("Build")));
}
