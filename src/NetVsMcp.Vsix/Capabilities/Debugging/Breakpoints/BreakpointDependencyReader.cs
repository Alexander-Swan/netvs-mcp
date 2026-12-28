using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;

internal sealed record AutomationBreakpointLabel(string Name, string? FunctionName, Func<bool> Stops);

internal readonly record struct BreakpointDependencyState(string? Name, bool? Enforced, string? Error)
{
    internal static readonly BreakpointDependencyState None = new(null, null, null);
}

// Reads native dependencies for one request. The native connection, the native label
// snapshot and the automation labels are each read once, on first use, so listing many
// dependent breakpoints stays linear. A connection failure is kept and reported for
// every dependent breakpoint without reconnecting. Use a fresh reader after creating
// or deleting breakpoints.
internal sealed class BreakpointDependencyReader
{
    internal const string StoppingPrerequisiteRequired =
        "A dependent breakpoint currently requires a stopping prerequisite. Non-stopping tracepoint prerequisites are unsupported because tracepoint collection suppresses the native hit notification.";

    private readonly Func<NativeBreakpointDependencies> connect;
    private readonly Func<IReadOnlyList<AutomationBreakpointLabel>> automation;
    private NativeBreakpointDependencies.Snapshot? native;
    private Exception? unavailable;
    private IReadOnlyList<AutomationBreakpointLabel>? labels;

    internal BreakpointDependencyReader(Func<NativeBreakpointDependencies> connect, Func<IReadOnlyList<AutomationBreakpointLabel>> automation)
    {
        this.connect = connect;
        this.automation = automation;
    }

    internal BreakpointDependencyState Read(string name, string? functionName, string? taggedName)
    {
        if (string.IsNullOrWhiteSpace(taggedName)) return BreakpointDependencyState.None;
        try
        {
            var snapshot = Native();
            var automationLabels = labels ??= automation();
            // VS owns the relationship, including conversion to a normal breakpoint
            // when the prerequisite is deleted or the user clears the checkbox.
            var actual = snapshot.ReadPrerequisite(snapshot.Resolve(name, functionName),
                automationLabels.Select(label => (label.Name, label.FunctionName)));
            if (actual is not null && automationLabels.Any(label => label.Name == actual && !label.Stops()))
                throw new NotSupportedException(StoppingPrerequisiteRequired);
            return new(actual, actual is not null, null);
        }
        catch (Exception ex)
        {
            var error = Describe(ex);
            Trace.WriteLine("NetVsMcp: native breakpoint dependency unavailable: " + error);
            return new(taggedName, false, error);
        }
    }

    private NativeBreakpointDependencies.Snapshot Native()
    {
        if (native is not null) return native;
        if (unavailable is not null) throw unavailable;
        try { return native = connect().Capture(); }
        catch (Exception ex)
        {
            unavailable = ex;
            throw;
        }
    }

    // Connect wraps the real cause (for example a missing internal type) in a generic
    // NotSupportedException; keep that cause so a VS update that breaks the adapter is visible.
    internal static string Describe(Exception ex) =>
        ex.InnerException is { } inner && ex is NotSupportedException
            ? $"{ex.Message} Cause: {inner.GetType().Name}: {inner.Message}"
            : ex.Message;
}
