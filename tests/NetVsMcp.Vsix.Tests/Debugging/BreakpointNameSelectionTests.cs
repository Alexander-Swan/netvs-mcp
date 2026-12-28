using System;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;

namespace NetVsMcp.Vsix.Tests.Debugging;

public sealed class BreakpointNameSelectionTests
{
    // Regression: breakpoint_remove(name) and breakpoint_enable(name) acted on every breakpoint with
    // that exact name, so removing a stopping breakpoint also removed a tracepoint at the same line.
    [Fact]
    public void AnAmbiguousExactNameIsRejectedBeforeAnythingChanges()
    {
        var error = Assert.Throws<ArgumentException>(() =>
            BreakpointNameSelection.EnsureUnique("Program.cs, line 119 character 9", ["one", "two"]));
        Assert.Contains("matches 2 breakpoints", error.Message);
        Assert.Contains("nothing was changed", error.Message);
    }

    [Theory]
    [InlineData("Program.cs, line 119 character 9", 0)]
    [InlineData("Program.cs, line 119 character 9", 1)]
    // Selection by documentPath and line still acts on every breakpoint at that line.
    [InlineData(null, 3)]
    [InlineData("  ", 3)]
    public void AUniqueNameOrALocationSelectionIsAccepted(string? name, int matches) =>
        BreakpointNameSelection.EnsureUnique(name, new string?[matches]);

    [Theory]
    [InlineData(null, null, false)]
    [InlineData("", "group", true)]
    [InlineData("one", "two", true)]
    public void TheAdviceNamesTheGroupToolsOnlyWhenAPointHasAGroup(string? first, string? second, bool hasGroup)
    {
        var error = Assert.Throws<ArgumentException>(() => BreakpointNameSelection.EnsureUnique("Program.cs, line 9", [first, second]));

        Assert.Equal(hasGroup, error.Message.Contains("breakpoint_group_remove"));
        Assert.Equal(first is null or "", error.Message.Contains("documentPath and line"));
    }
}
