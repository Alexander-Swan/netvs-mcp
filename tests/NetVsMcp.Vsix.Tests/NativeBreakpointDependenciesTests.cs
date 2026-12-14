using System;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;

namespace NetVsMcp.Vsix.Tests;

public sealed class NativeBreakpointDependenciesTests
{
    public sealed class Point(string name)
    {
        public string Name { get; } = name;
        private Point? prerequisite;
        public bool RejectSet { get; set; }
        public bool IgnoreSet { get; set; }
        public Point? PrerequisiteBreakpoint
        {
            get => prerequisite;
            set
            {
                if (RejectSet) throw new InvalidOperationException("native rejection");
                if (!IgnoreSet) prerequisite = value;
            }
        }
    }

    public sealed class Manager(params Point[] points)
    {
        public Array Breakpoints => points;
    }

    private static NativeBreakpointDependencies Adapter(params Point[] points) =>
        new(new Manager(points), typeof(Manager), typeof(Point));

    [Fact]
    public void ResolvesExactUniqueNameAndConfiguresNativeRelationship()
    {
        var a = new Point("A");
        var b = new Point("B");
        var adapter = Adapter(a, b);
        adapter.Set(adapter.Resolve("B"), adapter.Resolve("A"));
        Assert.Same(a, b.PrerequisiteBreakpoint);
        Assert.Equal("A", adapter.ReadPrerequisite(b));
        // A native UI change or prerequisite deletion must override persisted metadata.
        b.PrerequisiteBreakpoint = null;
        Assert.Null(adapter.ReadPrerequisite(b));
    }

    [Theory]
    [InlineData("a")]
    [InlineData("missing")]
    public void RejectsMissingOrInexactNames(string name) =>
        Assert.Throws<InvalidOperationException>(() => Adapter(new Point("A")).Resolve(name));

    [Fact]
    public void RejectsAmbiguousNames() =>
        Assert.Throws<InvalidOperationException>(() => Adapter(new Point("A"), new Point("A")).Resolve("A"));

    [Fact]
    public void MapsResolvedFunctionLabelAndReturnsAutomationName()
    {
        var a = new Point("Program.cs, line 22 character 9 ('Program.Prerequisite()')");
        var b = new Point("Program.cs, line 16 character 9 ('Program.Common(string)')") { PrerequisiteBreakpoint = a };
        var adapter = Adapter(a, b);
        Assert.Same(a, adapter.Resolve("Program.cs, line 22 character 9", "Program.Prerequisite()"));
        Assert.Equal("Program.cs, line 22 character 9", adapter.ReadPrerequisite(b,
            new[] { ("Program.cs, line 22 character 9", (string?)"Program.Prerequisite()") }));
        Assert.Throws<InvalidOperationException>(() => adapter.Resolve("Program.cs, line 22 character 9", "Other.Function()"));
    }

    [Fact]
    public void RejectsSelfAndCyclicDependenciesBeforeMutation()
    {
        var a = new Point("A");
        var b = new Point("B") { PrerequisiteBreakpoint = a };
        var adapter = Adapter(a, b);
        Assert.Throws<InvalidOperationException>(() => adapter.Set(a, a));
        Assert.Throws<InvalidOperationException>(() => adapter.Set(a, b));
        Assert.Null(a.PrerequisiteBreakpoint);
        Assert.Same(a, b.PrerequisiteBreakpoint);
    }

    [Fact]
    public void RejectsPreexistingCycles()
    {
        var a = new Point("A");
        var b = new Point("B") { PrerequisiteBreakpoint = a };
        a.PrerequisiteBreakpoint = b;
        Assert.Throws<InvalidOperationException>(() => Adapter(a, b).Set(new Point("C"), a));
    }

    [Fact]
    public void ReportsNativeRejectionWithoutReflectionEnvelope()
    {
        var failure = Assert.Throws<InvalidOperationException>(() => Adapter().Set(new Point("B") { RejectSet = true }, new Point("A")));
        Assert.Equal("native rejection", failure.Message);
    }

    [Fact]
    public void RequiresSuccessfulReadback() =>
        Assert.Throws<InvalidOperationException>(() => Adapter().Set(new Point("B") { IgnoreSet = true }, new Point("A")));

    [Fact]
    public void ReadbackRequiresSameObjectEvenWhenNamesMatch()
    {
        var b = new Point("B") { PrerequisiteBreakpoint = new Point("A"), IgnoreSet = true };
        Assert.Throws<InvalidOperationException>(() => Adapter().Set(b, new Point("A")));
    }

    [Fact]
    public void RejectsMissingNativeInterfaceProperties() =>
        Assert.Throws<NotSupportedException>(() => new NativeBreakpointDependencies(new object(), typeof(object), typeof(Point)));
}
