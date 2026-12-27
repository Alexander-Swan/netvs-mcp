using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Vsix.Capabilities.Debugging.Models;
using NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Services;

internal sealed partial class DebuggerCapabilityService
{
    private readonly TracepointResultsStore tracepointResults = new();
    private IDisposable? tracepointConcord;

    private void RefreshTracepointSources(Debugger debugger)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var sources = new List<TracepointSource>();
        var points = debugger.Breakpoints.Cast<Breakpoint>().ToArray();
        var locations = points.Where(p =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            return p.Enabled;
        }).GroupBy(p =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            return (p.File.Replace('\\', '/').ToUpperInvariant(), p.FileLine);
        })
            .ToDictionary(g => g.Key, g => g.Count());
        foreach (var point in points)
        {
            if (point is not EnvDTE80.Breakpoint2 native || string.IsNullOrWhiteSpace(native.Message)) continue;
            var metadata = BreakpointMetadata.FromBreakpoint(point);
            // One-time migration for messages wrapped by earlier versions. New messages stay unchanged.
            if (native.Message.StartsWith("[NetVsMcp.Trace:", StringComparison.Ordinal) && metadata.TracepointId is not null)
                metadata.ApplyTo(point);
            if (!point.Enabled || native.BreakWhenHit || string.IsNullOrWhiteSpace(point.File)) continue;
            sources.Add(new(point.Name, metadata.GroupName, point.File, point.FileLine, native.Message, metadata.TracepointFilePath,
                FileColumn(point)));
        }
        tracepointResults.SetSources(sources, locations.Where(p => p.Value > 1).Select(p => (p.Key.Item1, p.Key.FileLine)));
    }

    // The column only completes a record's location; a breakpoint that cannot report it still collects.
    private static int? FileColumn(Breakpoint point)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try { return point.FileColumn > 0 ? point.FileColumn : null; }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or NotSupportedException or NotImplementedException) { return null; }
    }

    private static bool IsContinuingTracepoint(Breakpoint point)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return point is EnvDTE80.Breakpoint2 native && !native.BreakWhenHit && !string.IsNullOrWhiteSpace(native.Message);
    }

    public async Task<TracepointRemoveResult> RemoveTracepointsAsync(TracepointRemoveRequest request, CancellationToken cancellationToken)
    {
        if ((request.Name is null) == (request.GroupName is null) || request.Name is not null && string.IsNullOrWhiteSpace(request.Name) ||
            request.FilePath is not null && string.IsNullOrWhiteSpace(request.FilePath))
            throw new ArgumentException("Select exactly one exact name or groupName; filePath must be nonempty when supplied.");
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var debugger = await GetDebuggerAsync();
        var points = debugger.Breakpoints.Cast<Breakpoint>().ToArray();
        if (request.Name is not null && points.Count(point =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                return string.Equals(point.Name, request.Name, StringComparison.Ordinal);
            }) > 1)
            throw new ArgumentException("The exact name is ambiguous. Assign a unique name or select a group.");
        var handles = new BreakpointGroupHandles<Breakpoint>();
        var memory = new List<TracepointSource>();
        foreach (var point in points)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!IsContinuingTracepoint(point)) continue;
            var metadata = BreakpointMetadata.FromBreakpoint(point);
            if (request.Name is not null ? !string.Equals(point.Name, request.Name, StringComparison.Ordinal) :
                !string.Equals(metadata.GroupName ?? string.Empty, request.GroupName!.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            handles.Add(point, BreakpointMetadata.ReadOwnershipTag(point));
            if (metadata.TracepointFilePath is null)
                memory.Add(new(point.Name, metadata.GroupName, point.File, point.FileLine, metadata.ActionMessage ?? string.Empty));
        }
        TracepointDumpResult? dump = null;
        if (request.FilePath is not null && memory.Count > 0)
            dump = await tracepointResults.DumpAsync(memory, request.FilePath, cancellationToken);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        // Revalidate the original handles after asynchronous disk work; never reselect by name/location.
        var removed = handles.Mutate(BreakpointMetadata.ReadOwnershipTag, point =>
        {
            ThreadHelper.ThrowIfNotOnUIThread();
            if (!IsContinuingTracepoint(point)) throw new InvalidOperationException("A selected tracepoint became a stopping breakpoint; removal stopped.");
            point.Delete();
        }, cancellationToken);
        RefreshTracepointSources(debugger);
        return new(handles.Count, removed, dump?.FilePath, dump?.Records ?? 0, dump?.ThroughSequence);
    }

    private static void ValidateTracepointScope(string? name, string? group, string? file, int? line, bool all, bool clearing)
    {
        var selectors = (name is null ? 0 : 1) + (group is null ? 0 : 1) + (file is null ? 0 : 1) + (all ? 1 : 0);
        if (selectors > 1 || (clearing && selectors != 1) || (name is not null && string.IsNullOrWhiteSpace(name)) ||
            (file is not null && string.IsNullOrWhiteSpace(file)) || (line.HasValue && (line < 1 || file is null)))
            throw new ArgumentException("Select name, groupName, or documentPath (with optional line). Clearing requires one selector or all=true.");
    }

    public async Task<TracepointResultsClearResult> ClearTracepointResultsAsync(TracepointResultsClearRequest request, CancellationToken cancellationToken)
    {
        ValidateTracepointScope(request.Name, request.GroupName, request.DocumentPath, request.Line, request.All, true);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        await GetDebuggerAsync();
        if (request.DocumentPath is not null)
            request = request with { DocumentPath = ResolveDocumentPath(await GetDteAsync(), request.DocumentPath) };
        cancellationToken.ThrowIfCancellationRequested();
        return tracepointResults.Clear(request);
    }

    public async Task<TracepointResultsResult> GetTracepointResultsAsync(TracepointResultsRequest request, CancellationToken cancellationToken)
    {
        ValidateTracepointScope(request.Name, request.GroupName, request.DocumentPath, request.Line, false, false);
        if (request.AfterSequence < 0 || request.MaxRecords < 1 || request.MaxRecords > 500)
            throw new ArgumentException("afterSequence must be nonnegative and maxRecords must be 1-500.");
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var debugger = await GetDebuggerAsync();
        RefreshTracepointSources(debugger);
        if (request.DocumentPath is not null)
            request = request with { DocumentPath = ResolveDocumentPath(await GetDteAsync(), request.DocumentPath) };
        return tracepointResults.Read(request);
    }
}
