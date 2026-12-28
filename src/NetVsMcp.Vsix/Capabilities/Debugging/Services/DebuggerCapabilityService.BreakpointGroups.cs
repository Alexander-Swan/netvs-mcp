using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;
using NetVsMcp.Vsix.Capabilities.Debugging.Models;
using BreakpointInfo = NetVsMcp.Vsix.Capabilities.Debugging.Models.BreakpointInfo;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Services;

internal sealed partial class DebuggerCapabilityService
{
    public async Task<BreakpointGroupOperationResult> MutateBreakpointGroupAsync(
        BreakpointGroupMutationRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.GroupName)) throw new ArgumentException("Group name is required.");
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var debugger = await GetDebuggerAsync();
        var group = request.GroupName.Trim();
        var handles = new BreakpointGroupHandles<Breakpoint>();
        var all = debugger.Breakpoints;
        // Only used when enabling or disabling; deletion returns no rows.
        var dependencies = CreateDependencyReader(all);
        foreach (Breakpoint breakpoint in all)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (string.Equals(BreakpointMetadata.FromBreakpoint(breakpoint).GroupName, group, StringComparison.OrdinalIgnoreCase))
                handles.Add(breakpoint, BreakpointMetadata.ReadOwnershipTag(breakpoint));
        }
        var updated = new List<NetVsMcp.Contracts.Debugging.BreakpointInfo>();
        // No awaits or location/name re-query between membership validation and mutation.
        // A colocated caller breakpoint is never selected through an owned handle.
        var count = handles.Mutate(BreakpointMetadata.ReadOwnershipTag, breakpoint =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (request.Enabled is { } enabled)
            {
                breakpoint.Enabled = enabled;
                var row = BreakpointInfo.FromBreakpoint(breakpoint, dependencies);
                updated.Add(new(row.Name, row.File, row.Line, row.Column, row.FunctionName, row.Condition, row.Enabled,
                    row.Action, row.ActionMessage, row.ContinueAfterAction, row.HitCount, row.HitCountType, row.DependsOnBreakpointName, row.GroupName, row.DependencyEnforced,
                    row.DependencyError));
            }
            else breakpoint.Delete();
        }, cancellationToken);
        RefreshTracepointSources(debugger);
        return new(group, handles.Count, count, updated);
    }
}
