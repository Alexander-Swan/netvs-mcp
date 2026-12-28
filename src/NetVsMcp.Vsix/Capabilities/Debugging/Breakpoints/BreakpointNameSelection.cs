using System;
using System.Collections.Generic;
using System.Linq;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;

// Visual Studio names a breakpoint after its location ("Program.cs, line 42 character 9"), so a
// stopping breakpoint and a tracepoint at the same line share a name. A name that selects more
// than one breakpoint is rejected before anything changes, instead of acting on all of them.
internal static class BreakpointNameSelection
{
    internal static void EnsureUnique(string? name, IReadOnlyCollection<string?> groups)
    {
        if (string.IsNullOrWhiteSpace(name) || groups.Count <= 1) return;
        var advice = "Use tracepoint_remove for a tracepoint.";
        if (groups.Any(group => !string.IsNullOrWhiteSpace(group)))
            advice += " Select a breakpoint that has a group with breakpoint_group_remove or breakpoint_group_enable.";
        if (groups.Any(string.IsNullOrWhiteSpace))
            advice += " For breakpoints without a group, pass documentPath and line instead of the name: that selects every " +
                "breakpoint on the line. After removing them, set the ones to keep again, each with its own groupName.";
        throw new ArgumentException($"The exact name '{name}' matches {groups.Count} breakpoints, so nothing was changed. " + advice);
    }
}
