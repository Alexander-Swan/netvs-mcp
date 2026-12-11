using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Protocol;

namespace NetVsMcp.Broker.Services;

internal sealed partial class InspectionResponseFormatter : IInspectionResponseFormatter
{
    public BreakpointDiagnosticsOutput FormatBreakpointDiagnostics(BreakpointDiagnosticsResult result)
    {
        var notifications = result.ErrorNotifications.Select(notification => new BreakpointErrorNotificationOutput(
            notification.Sequence,
            notification.Generation,
            notification.ProcessId,
            notification.ErrorType,
            notification.Message,
            notification.MessageTruncated,
            notification.RawFlags)).ToArray();

        return new BreakpointDiagnosticsOutput(
            result.State,
            result.Offset,
            result.TotalBreakpoints,
            result.NextOffset,
            result.Breakpoints,
            result.ErrorObservationAvailable,
            notifications,
            result.ErrorNotificationsTruncated,
            result.Message);
    }

    // Keep identity once per public response, and only when explicitly requested.
    public ToolResponse<T> Format<T>(ToolResponse<T> response, bool includeContext, string? solutionPath = null)
    {
        if (response.Value is null) return response;
        object value = response.Value switch
        {
            FindReferencesResult r => r with
            {
                Symbol = r.Symbol is null ? null : r.Symbol with { File = CompactSourcePath(r.Symbol.File, solutionPath) },
                References = r.References.Select(reference => reference with
                {
                    File = CompactSourcePath(reference.File, solutionPath),
                    Symbol = reference.Symbol with { File = CompactSourcePath(reference.Symbol.File, solutionPath) }
                }).ToArray()
            },
            LocalsResult r => r with { Context = includeContext ? r.Context : null },
            CallStackResult r => r with { Context = includeContext ? r.Context : null },
            EvaluateExpressionResult r => r with { Context = includeContext ? r.Context : null },
            WatchListResult r => r with { Context = includeContext ? r.Context : null },
            WatchOperationResult r => r with { Context = includeContext ? r.Context : null },
            DebugSetVariableResult r => r with { Evaluation = r.Evaluation is null ? null : r.Evaluation with { Context = includeContext ? r.Evaluation.Context : null } },
            DebugEvalManyResult r => r with { Context = includeContext ? r.Context : null,
                Results = r.Results.Select(item => item with { Context = null }).ToArray() },
            DebugFrameInspectionResult r => r with { Context = includeContext ? r.Context ?? r.Expansion?.Context : null,
                Expansion = r.Expansion is null ? null : r.Expansion with { Context = null },
                Locals = r.Locals is null ? null : r.Locals with { Context = null },
                CallStack = r.CallStack is null ? null : r.CallStack with { Context = null },
                Watch = r.Watch is null ? null : r.Watch with { Context = null },
                Results = r.Results.Select(item => item with { Context = null }).ToArray() },
            DebugSnapshotResult r => r with { Context = includeContext ? r.Context ?? r.Locals?.Context ?? r.CallStack?.Context ?? r.Watch?.Context : null,
                Locals = r.Locals is null ? null : r.Locals with { Context = null },
                CallStack = r.CallStack is null ? null : r.CallStack with { Context = null },
                Watch = r.Watch is null ? null : r.Watch with { Context = null } },
            _ => response.Value
        };
        return response with { Value = (T)value };
    }

    internal static string? CompactSourcePath(string? file, string? solutionPath)
    {
        if (file is null || solutionPath is null || !Path.IsPathRooted(file) || !Path.IsPathRooted(solutionPath)) return file;
        try
        {
            var directory = Path.GetDirectoryName(Path.GetFullPath(solutionPath));
            if (directory is null) return file;
            var relative = PortablePath.GetRelativePath(directory, Path.GetFullPath(file));
            return Path.IsPathRooted(relative) || relative == ".." || relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal)
                ? file : relative.Replace('\\', '/');
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException) { return file; }
    }
}
