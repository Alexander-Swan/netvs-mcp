using System;
using System.Linq;
using NetVsMcp.Vsix.Sessions;
using Xunit;

namespace NetVsMcp.Vsix.Tests.Sessions;

public class VisualStudioStateChangeEventsTests
{
    [Theory]
    [InlineData(nameof(VisualStudioStateChangeKind.SolutionOpened), "solution.opened")]
    [InlineData(nameof(VisualStudioStateChangeKind.SolutionClosed), "solution.closed")]
    [InlineData(nameof(VisualStudioStateChangeKind.ActiveDocumentChanged), "document.activeChanged")]
    [InlineData(nameof(VisualStudioStateChangeKind.DebuggerModeChanged), "debugger.modeChanged")]
    [InlineData(nameof(VisualStudioStateChangeKind.ActiveWindowChanged), "window.activeChanged")]
    [InlineData(nameof(VisualStudioStateChangeKind.DocumentSaved), "document.saved")]
    public void EventKind_NamesStateChangesLikeTheOtherSessionEvents(string kind, string expected) =>
        Assert.Equal(expected, VisualStudioStateChangeEvents.EventKind(Parse(kind)));

    [Theory]
    [InlineData(nameof(VisualStudioStateChangeKind.BuildStarted))]
    [InlineData(nameof(VisualStudioStateChangeKind.BuildCompleted))]
    public void EventKind_LeavesBuildsToTheBuildServiceEvents(string kind) =>
        Assert.Null(VisualStudioStateChangeEvents.EventKind(Parse(kind)));

    private static VisualStudioStateChangeKind Parse(string kind) => (VisualStudioStateChangeKind)Enum.Parse(typeof(VisualStudioStateChangeKind), kind);

    [Fact]
    public void EventKind_CoversEveryKindExceptBuilds()
    {
        var unnamed = Enum.GetValues(typeof(VisualStudioStateChangeKind)).Cast<VisualStudioStateChangeKind>()
            .Where(k => VisualStudioStateChangeEvents.EventKind(k) is null).ToArray();
        Assert.Equal(new[] { VisualStudioStateChangeKind.BuildStarted, VisualStudioStateChangeKind.BuildCompleted }, unnamed);
    }
}
