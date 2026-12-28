using NetVsMcp.Vsix.Capabilities.Debugging.Models;
using NetVsMcp.Vsix.Capabilities.Debugging.Services;
using Xunit;

namespace NetVsMcp.Vsix.Tests.Debugging;

// S14-A06: a repeated identical tracepoint_set must not add a second point that doubles every hit.
public class BreakpointOverlapTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("  ", "")]
    [InlineData("i > 3", "i > 3")]
    [InlineData(" i > 3 ", "i > 3")]
    public void SameCondition_TreatsMatchingAndMissingConditionsAsOverlapping(string? existing, string? requested) =>
        Assert.True(DebuggerCapabilityService.SameCondition(existing, requested));

    [Theory]
    [InlineData(null, "i > 3")]
    [InlineData("i > 3", "i > 4")]
    [InlineData("i > 3", "I > 3")]
    public void SameCondition_LetsADifferentConditionAddItsOwnPoint(string? existing, string? requested) =>
        Assert.False(DebuggerCapabilityService.SameCondition(existing, requested));

    [Theory]
    [InlineData(null, null, true)]
    [InlineData("", null, true)]
    [InlineData("p{i}", "p{i}", true)]
    [InlineData("value={value}", "p{i}", false)]
    [InlineData(null, "p{i}", false)]
    [InlineData("p{i}", "P{i}", false)]
    public void SameAction_OnlyAnIdenticalMessageIsARepeat(string? existing, string? requested, bool expected) =>
        Assert.Equal(expected, DebuggerCapabilityService.SameAction(existing, requested));

    [Theory]
    [InlineData(null, null, null, null, true)]
    [InlineData(null, null, 0, null, true)]
    [InlineData(2, "equals", 2, null, true)]
    [InlineData(2, "equals", 2, "Equal", true)]
    [InlineData(2, "equals", 5, "equals", false)]
    [InlineData(2, "equals", 2, "multiple", false)]
    [InlineData(null, null, 2, "equals", false)]
    [InlineData(2, "equals", null, null, false)]
    public void SameSettings_AnotherHitCountIsAnotherPoint(int? count, string? type, int? requestedCount, string? requestedType, bool expected) =>
        Assert.Equal(expected, DebuggerCapabilityService.SameSettings(null, new BreakpointMetadata { HitCount = count, HitCountType = type },
            new BreakpointSetRequest { HitCount = requestedCount, HitCountType = requestedType }));

    [Theory]
    [InlineData(9, 9, true)]
    [InlineData(23, 9, false)]
    // Visual Studio has not resolved one of them to a statement yet, so they may be the same.
    [InlineData(1, 9, true)]
    [InlineData(9, 1, true)]
    public void SameStatement_ComparesTheColumnsVisualStudioChose(int existing, int added, bool expected) =>
        Assert.Equal(expected, DebuggerCapabilityService.SameStatement(existing, added));

    [Fact]
    public void ADependentPointConflictsWithAnyPointAtItsStatement()
    {
        var existing = new BreakpointMetadata { ActionMessage = "x" };
        var request = new BreakpointSetRequest { Condition = "i == 1" };

        Assert.False(DebuggerCapabilityService.Conflicts(string.Empty, existing, request));

        request.DependsOnBreakpointName = "Program.cs, line 3";

        Assert.True(DebuggerCapabilityService.Conflicts(string.Empty, existing, request));
    }

    [Fact]
    public void TheRefusalNamesTheExistingPointAndTheReason()
    {
        var repeated = DebuggerCapabilityService.OverlapMessage("Program.cs", 9, "Program.cs, line 9", "mine", false);
        var dependent = DebuggerCapabilityService.OverlapMessage("Program.cs", 9, "Program.cs, line 9", null, true);

        Assert.Contains("already exists at 'Program.cs:9' (name 'Program.cs, line 9', group 'mine')", repeated);
        Assert.Contains("cannot share a statement", dependent);
        Assert.Contains("(name 'Program.cs, line 9')", dependent);
    }

    // S13-C012: the requested point differs, so advice to change its settings would not help.
    [Fact]
    public void AMergedPointIsNotCalledARepeat()
    {
        var merged = DebuggerCapabilityService.MergedMessage("Program.cs", 9, "Program.cs, line 9", "mine");

        Assert.Contains("already has a breakpoint (name 'Program.cs, line 9', group 'mine')", merged);
        Assert.DoesNotContain("different condition", merged);
    }
}
