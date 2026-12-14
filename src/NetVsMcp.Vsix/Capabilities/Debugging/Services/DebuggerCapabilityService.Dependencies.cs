using System;
using System.Collections.Generic;
using System.Diagnostics;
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
            throw new InvalidOperationException("The prerequisite name must identify exactly one existing breakpoint.");
        ValidateBreakpointPrerequisite(matches[0]);
        var parent = adapter.Resolve(matches[0].Name, matches[0].FunctionName);
        return (adapter, parent, new HashSet<IntPtr>(points.Select(BreakpointIdentity)));
    }

    internal static void ValidateBreakpointPrerequisite(Breakpoint breakpoint)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (breakpoint is not EnvDTE80.Breakpoint2 native || !native.BreakWhenHit)
            throw new NotSupportedException("A dependent breakpoint currently requires a stopping prerequisite. Non-stopping tracepoint prerequisites are unsupported because tracepoint collection suppresses the native hit notification.");
    }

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

    internal static (string? Name, bool? Enforced) ReadBreakpointDependency(Breakpoint breakpoint, string? taggedName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (string.IsNullOrWhiteSpace(taggedName)) return (null, null);
        try
        {
            var adapter = NativeBreakpointDependencies.Connect();
            // VS owns the relationship, including conversion to a normal breakpoint
            // when the prerequisite is deleted or the user clears the checkbox.
            var actual = adapter.ReadPrerequisite(adapter.Resolve(breakpoint.Name, breakpoint.FunctionName),
                breakpoint.Collection.Cast<Breakpoint>().Select(point =>
                {
                    ThreadHelper.ThrowIfNotOnUIThread();
                    return (point.Name, (string?)point.FunctionName);
                }));
            if (actual is not null)
            {
                foreach (Breakpoint parent in breakpoint.Collection)
                    if (parent.Name == actual) ValidateBreakpointPrerequisite(parent);
            }
            return (actual, actual is not null);
        }
        catch (Exception ex)
        {
            Trace.WriteLine("NetVsMcp: native breakpoint dependency unavailable: " + ex.Message);
            return (taggedName, false);
        }
    }
}
