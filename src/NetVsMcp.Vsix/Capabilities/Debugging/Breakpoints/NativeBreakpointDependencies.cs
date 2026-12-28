using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.ExceptionServices;
using System.Runtime.InteropServices;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;

// This is a version-probed adapter to VS's own dependent-breakpoint implementation.
// The internal interop assembly is supplied by VS, never copied into the VSIX. Using
// its actual interface metadata avoids duplicating internal COM vtables or guessing
// breakpoint identity from a file/line. No Concord/tracepoint callbacks are involved.
internal sealed class NativeBreakpointDependencies
{
    private readonly object manager;
    private readonly PropertyInfo breakpoints;
    private readonly PropertyInfo name;
    private readonly PropertyInfo prerequisite;

    internal NativeBreakpointDependencies(object manager, Type managerType, Type breakpointType)
    {
        this.manager = manager;
        breakpoints = managerType.GetProperty("Breakpoints") ?? throw Unsupported();
        name = breakpointType.GetProperty("Name") ?? throw Unsupported();
        prerequisite = breakpointType.GetProperty("PrerequisiteBreakpoint") ?? throw Unsupported();
        if (!prerequisite.CanRead || !prerequisite.CanWrite) throw Unsupported();
    }

    internal static NativeBreakpointDependencies Connect()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            const string assemblyName = "Microsoft.VisualStudio.Debugger.Interop.Internal";
            const string prefix = assemblyName + ".";
            var assembly = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(a => a.GetName().Name == assemblyName)
                ?? Assembly.Load(assemblyName);
            var debuggerType = assembly.GetType(prefix + "IDebuggerInternal", true)!;
            var managerType = assembly.GetType(prefix + "IBreakpointManager", true)!;
            var breakpointType = assembly.GetType(prefix + "IBreakpoint170", true)!;
            var service = Package.GetGlobalService(typeof(SVsShellDebugger)) ?? throw Unsupported();
            var manager = Read(debuggerType.GetProperty("BreakpointManager") ?? throw Unsupported(), service)
                ?? throw Unsupported();
            return new(manager, managerType, breakpointType);
        }
        catch (Exception ex) when (ex is not NotSupportedException)
        {
            throw new NotSupportedException("This Visual Studio instance does not expose native breakpoint dependencies. No dependency was configured.", ex);
        }
    }

    // Reads every native breakpoint label once. Reuse one snapshot across a
    // read-only request; take a fresh one after creating or deleting breakpoints.
    internal Snapshot Capture()
    {
        var points = ((IEnumerable?)Read(breakpoints, manager) ?? throw Unsupported()).Cast<object>()
            .Select(point => (Point: point, Label: (string?)Read(name, point))).ToArray();
        return new(this, points);
    }

    internal object Resolve(string exactName, string? functionName = null) => Capture().Resolve(exactName, functionName);

    internal sealed class Snapshot
    {
        private readonly NativeBreakpointDependencies owner;
        private readonly (object Point, string? Label)[] points;

        internal Snapshot(NativeBreakpointDependencies owner, (object Point, string? Label)[] points)
        {
            this.owner = owner;
            this.points = points;
        }

        internal object Resolve(string exactName, string? functionName = null)
        {
            var candidates = points.Where(entry => MatchesLabel(entry.Label, exactName, functionName)).ToArray();
            if (candidates.Length != 1)
                throw new InvalidOperationException($"Breakpoint name '{exactName}' must identify exactly one native breakpoint (found {candidates.Length}). Use a unique breakpoint name.");
            return candidates[0].Point;
        }

        internal string? ReadPrerequisite(object point, IEnumerable<(string Name, string? FunctionName)> automationLabels)
        {
            var parent = Read(owner.prerequisite, point);
            if (parent is null) return null;
            var nativeName = (string?)Read(owner.name, parent);
            var matches = automationLabels.Where(label => MatchesLabel(nativeName, label.Name, label.FunctionName)).ToArray();
            if (matches.Length != 1 || !IdentityComparer.Instance.Equals(Resolve(matches[0].Name, matches[0].FunctionName), parent))
                throw new InvalidOperationException("The native prerequisite cannot be mapped to one exact automation breakpoint.");
            return matches[0].Name;
        }
    }

    // VS's native label optionally appends the resolved function to DTE.Name.
    // Match the complete label from both DTE fields; never use a source prefix.
    private static bool MatchesLabel(string? nativeName, string automationName, string? functionName) =>
        string.Equals(nativeName, automationName, StringComparison.Ordinal) ||
        (!string.IsNullOrEmpty(functionName) && string.Equals(nativeName, automationName + " ('" + functionName + "')", StringComparison.Ordinal));

    internal string? ReadPrerequisite(object point, IEnumerable<(string Name, string? FunctionName)> automationLabels) =>
        Capture().ReadPrerequisite(point, automationLabels);

    internal string? ReadPrerequisite(object point)
    {
        var parent = Read(prerequisite, point);
        return parent is null ? null : (string?)Read(name, parent);
    }

    internal void Set(object point, object parent)
    {
        // Check before mutation, including an existing chain that would create a cycle.
        var seen = new HashSet<object>(IdentityComparer.Instance);
        for (var ancestor = parent; ancestor is not null; ancestor = Read(prerequisite, ancestor))
        {
            if (IdentityComparer.Instance.Equals(ancestor, point) || !seen.Add(ancestor))
                throw new InvalidOperationException("A breakpoint dependency cannot refer to itself or form a cycle.");
        }
        try { prerequisite.SetValue(point, parent); }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
        if (!IdentityComparer.Instance.Equals(Read(prerequisite, point), parent))
            throw new InvalidOperationException("Visual Studio did not retain the requested breakpoint dependency.");
    }

    private sealed class IdentityComparer : IEqualityComparer<object>
    {
        internal static readonly IdentityComparer Instance = new();
        public new bool Equals(object? x, object? y) => ReferenceEquals(x, y) ||
            (x is not null && y is not null && Marshal.IsComObject(x) && Marshal.IsComObject(y) && Identity(x) == Identity(y));
        public int GetHashCode(object value) => Marshal.IsComObject(value) ? Identity(value).GetHashCode() : RuntimeHelpers.GetHashCode(value);
        private static IntPtr Identity(object value)
        {
            var pointer = Marshal.GetIUnknownForObject(value);
            try { return pointer; } finally { Marshal.Release(pointer); }
        }
    }

    private static object? Read(PropertyInfo property, object instance)
    {
        try { return property.GetValue(instance); }
        catch (TargetInvocationException ex) when (ex.InnerException is not null)
        {
            ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
            throw;
        }
    }

    private static NotSupportedException Unsupported() =>
        new("This Visual Studio instance does not expose native breakpoint dependencies. No dependency was configured.");
}
