using System;
using System.Collections.Generic;
using System.Linq;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Services;

internal sealed partial class DebuggerCapabilityService
{
    private static (NativeBreakpointDependencies Adapter, object Parent, HashSet<IntPtr> Existing)? PrepareBreakpointDependency(
        EnvDTE.Debugger debugger, string? prerequisiteName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (string.IsNullOrWhiteSpace(prerequisiteName)) return null;
        // Probe and resolve before creating anything. An unsupported VS must not leave
        // an ordinary, unexpectedly stopping breakpoint behind.
        var adapter = NativeBreakpointDependencies.Connect();
        var points = debugger.Breakpoints.Cast<Breakpoint>().ToArray();
        var matches = points.Where(point =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            return string.Equals(point.Name, prerequisiteName!.Trim(), StringComparison.Ordinal);
        }).ToArray();
        if (matches.Length != 1)
            throw new ArgumentException("The prerequisite name must identify exactly one existing breakpoint. Call breakpoint_list for exact names.", "dependsOnBreakpointName");
        ValidateBreakpointPrerequisite(matches[0]);
        var parent = adapter.Resolve(matches[0].Name, matches[0].FunctionName);
        return (adapter, parent, new HashSet<IntPtr>(points.Select(BreakpointIdentity)));
    }

    internal static void ValidateBreakpointPrerequisite(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (!IsStopping(breakpoint))
            throw new NotSupportedException(BreakpointDependencyReader.StoppingPrerequisiteRequired);
    }

    private static bool IsStopping(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return breakpoint is EnvDTE80.Breakpoint2 native && native.BreakWhenHit;
    }

    // One reader per request: pass it to every BreakpointInfo.FromBreakpoint call that
    // reads the same collection without creating or deleting breakpoints in between.
    internal static BreakpointDependencyReader CreateDependencyReader(EnvDTE.Breakpoints collection) =>
        new(NativeBreakpointDependencies.Connect, () =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            return collection.Cast<Breakpoint>().Select(point =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                return new AutomationBreakpointLabel(point.Name, point.FunctionName, () =>
                {
                    ThreadHelper.ThrowIfNotOnUIThread();
                    return IsStopping(point);
                });
            }).ToArray();
        });

    internal static void ConfigureBreakpointDependency(EnvDTE.Breakpoints created,
        (NativeBreakpointDependencies Adapter, object Parent, HashSet<IntPtr> Existing) dependency, Action configure)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var owned = created.Cast<Breakpoint>().Where(p => !dependency.Existing.Contains(BreakpointIdentity(p))).ToArray();
        try
        {
            // Add can reuse a caller's existing breakpoint. Never reconfigure or delete it.
            if (created.Count != 1 || owned.Length != 1)
                throw new InvalidOperationException("A dependent breakpoint must create exactly one new breakpoint. Choose a distinct location.");
            var target = dependency.Adapter.Resolve(owned[0].Name, owned[0].FunctionName);
            dependency.Adapter.Set(target, dependency.Parent);
            configure();
        }
        catch (Exception failure)
        {
            var failures = new List<Exception> { failure };
            foreach (var point in owned)
            {
                try { point.Delete(); }
                catch (Exception cleanup) { failures.Add(cleanup); }
            }
            if (failures.Count > 1)
                throw new InvalidOperationException("Dependent breakpoint setup failed and a newly created breakpoint could not be removed. Inspect breakpoint_list before continuing.",
                    new AggregateException(failures));
            throw;
        }
    }

    internal static BreakpointDependencyState ReadBreakpointDependency(Breakpoint breakpoint, string? taggedName,
        BreakpointDependencyReader? reader = null)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (string.IsNullOrWhiteSpace(taggedName)) return BreakpointDependencyState.None;
        reader ??= CreateDependencyReader(breakpoint.Collection);
        return reader.Read(breakpoint.Name, breakpoint.FunctionName, taggedName);
    }
}
