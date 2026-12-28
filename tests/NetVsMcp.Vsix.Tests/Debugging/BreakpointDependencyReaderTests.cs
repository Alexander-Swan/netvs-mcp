using System;
using System.Collections.Generic;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;
using Point = NetVsMcp.Vsix.Tests.NativeBreakpointDependenciesTests.Point;

namespace NetVsMcp.Vsix.Tests.Debugging;

public sealed class BreakpointDependencyReaderTests
{
    public sealed class CountingManager(params Point[] points)
    {
        public int Reads { get; private set; }
        public Array Breakpoints
        {
            get
            {
                Reads++;
                return points;
            }
        }
    }

    private sealed class Harness
    {
        internal int Connects;
        internal int LabelReads;
        internal readonly CountingManager Manager;
        internal readonly BreakpointDependencyReader Reader;

        internal Harness(IReadOnlyList<AutomationBreakpointLabel> labels, Point[] points, Exception? connectFailure = null)
        {
            Manager = new CountingManager(points);
            Reader = new(() =>
            {
                Connects++;
                if (connectFailure is not null) throw connectFailure;
                return new NativeBreakpointDependencies(Manager, typeof(CountingManager), typeof(Point));
            }, () =>
            {
                LabelReads++;
                return labels;
            });
        }
    }

    private static AutomationBreakpointLabel Label(string name, bool stops = true) => new(name, null, () => stops);

    [Fact]
    public void ConnectsAndReadsNativeBreakpointsOnceAcrossManyDependents()
    {
        var a = new Point("A");
        var points = new List<Point> { a };
        var labels = new List<AutomationBreakpointLabel> { Label("A") };
        for (var i = 0; i < 20; i++)
        {
            points.Add(new Point("B" + i) { PrerequisiteBreakpoint = a });
            labels.Add(Label("B" + i));
        }
        var harness = new Harness(labels, points.ToArray());

        for (var i = 0; i < 20; i++)
            Assert.Equal(new BreakpointDependencyState("A", true, null), harness.Reader.Read("B" + i, null, "A"));

        Assert.Equal(1, harness.Connects);
        Assert.Equal(1, harness.Manager.Reads);
        Assert.Equal(1, harness.LabelReads);
    }

    [Fact]
    public void UntaggedBreakpointDoesNotConnect()
    {
        var harness = new Harness([Label("A")], [new Point("A")]);

        Assert.Equal(BreakpointDependencyState.None, harness.Reader.Read("A", null, null));
        Assert.Equal(BreakpointDependencyState.None, harness.Reader.Read("A", null, " "));
        Assert.Equal(0, harness.Connects);
    }

    [Fact]
    public void ConnectFailureIsKeptAndReportedWithItsCauseForEveryDependent()
    {
        var failure = new NotSupportedException("This Visual Studio instance does not expose native breakpoint dependencies.",
            new TypeLoadException("Could not load type IBreakpoint170."));
        var harness = new Harness([Label("A"), Label("B"), Label("C")], [], failure);

        var first = harness.Reader.Read("B", null, "A");
        var second = harness.Reader.Read("C", null, "A");

        Assert.Equal(1, harness.Connects);
        Assert.Equal(first, second);
        Assert.Equal("A", first.Name);
        Assert.False(first.Enforced);
        Assert.Equal("This Visual Studio instance does not expose native breakpoint dependencies. Cause: TypeLoadException: Could not load type IBreakpoint170.", first.Error);
    }

    [Fact]
    public void NonStoppingPrerequisiteReportsWhyItIsNotEnforced()
    {
        var a = new Point("A");
        var harness = new Harness([Label("A", stops: false), Label("B")], [a, new Point("B") { PrerequisiteBreakpoint = a }]);

        var state = harness.Reader.Read("B", null, "A");

        Assert.Equal("A", state.Name);
        Assert.False(state.Enforced);
        Assert.Equal(BreakpointDependencyReader.StoppingPrerequisiteRequired, state.Error);
    }

    [Fact]
    public void ClearedNativePrerequisiteIsNotAnError()
    {
        // The user cleared the checkbox or deleted the prerequisite: VS reports no relationship.
        var harness = new Harness([Label("A"), Label("B")], [new Point("A"), new Point("B")]);

        Assert.Equal(new BreakpointDependencyState(null, false, null), harness.Reader.Read("B", null, "A"));
    }

    [Fact]
    public void LabelMismatchIsReportedAsError()
    {
        // A translated or changed native label leaves the dependent without a native match.
        var harness = new Harness([Label("A"), Label("B")], [new Point("A"), new Point("B (localized)")]);

        var state = harness.Reader.Read("B", "Program.Main()", "A");

        Assert.False(state.Enforced);
        Assert.Contains("found 0", state.Error);
    }
}
