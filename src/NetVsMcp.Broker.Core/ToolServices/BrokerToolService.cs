using NetVsMcp.Contracts;
using NetVsMcp.Broker.Analytics;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Interfaces;
using NetVsMcp.Contracts.Logging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Services;

[McpServerToolType]
internal sealed partial class BrokerToolService
{
    private const string DocumentPathParameterDescription = "Solution-relative or absolute path; prefer forward slashes.";
    private const string PathParameterDescription = "Use the argument name path, not documentPath. Solution-relative or absolute path; prefer forward slashes.";
    private const string OptionalDocumentPathParameterDescription = "Optional solution-relative or absolute path; prefer forward slashes.";
    private const string DocumentPathsParameterDescription = "Solution-relative or absolute paths; prefer forward slashes.";
    private const string LineParameterDescription = "1-based line number.";
    private const string ColumnParameterDescription = "1-based column number.";

    private static readonly BrokerToolDescriptor[] ToolDescriptors = CreateToolDescriptors();
    internal static IReadOnlyList<BrokerToolDescriptor> DiscoveryDescriptors => ToolDescriptors;
    private static readonly JsonSerializerOptions UsageSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    private static readonly VsCapability[] VisualStudioCapabilities =
    [
        VsCapability.Editor,
        VsCapability.Navigation,
        VsCapability.Build,
        VsCapability.Debugger,
        VsCapability.Diagnostics,
        VsCapability.Tests,
        VsCapability.ProjectSystem
    ];

    private readonly BrokerRuntime _runtime;
    private readonly DialogAutomationCoordinator _dialogs;
    private readonly IInspectionResponseFormatter _inspectionResponseFormatter;

    public BrokerToolService(BrokerRuntime runtime, IInspectionResponseFormatter inspectionResponseFormatter)
    {
        _runtime = runtime;
        _dialogs = runtime.Dialogs;
        _inspectionResponseFormatter = inspectionResponseFormatter;
    }

    internal BrokerToolService(BrokerRuntime runtime, IDialogAutomationService dialogs)
        : this(runtime, new InspectionResponseFormatter())
    {
        _dialogs = new DialogAutomationCoordinator(dialogs);
    }

    private const string SessionSelectorDescription = "Session ID, exact solution name, or full solution path. Omit for normal active/single-session routing. Ambiguous matches require a unique session ID.";

    // Opt-in adapter: tools can migrate independently while legacy routing remains unchanged.
    private Task<ToolResponse<T>> WithSessionSelector<T>(string? session, Func<string?, Task<ToolResponse<T>>> operation)
    {
        if (session is null) return operation(null);
        if (string.IsNullOrWhiteSpace(session))
            return Task.FromResult(FailWithCode<T>("session must be a session ID, solution name, or full solution path.", ToolErrorCodes.InvalidRequest));
        var route = _runtime.Sessions.ResolveSelector(session);
        if (!route.Success || route.Session is null)
            return Task.FromResult(FailWithCode<T>((route.Message ?? "Unable to select session.") +
                " Call vs_list_sessions and pass session with a unique session ID.", ToolErrorCodes.SessionRoutingFailed));
        return operation(route.Session.SessionId);
    }

    private static RoutingTarget? CreateTarget(
        string? sessionId,
        string? solutionName,
        string? solutionPath,
        int? processId = null,
        string? workspacePath = null,
        string? rootPath = null)
    {
        if (StringGuard.IsNullOrWhiteSpace(sessionId) &&
            StringGuard.IsNullOrWhiteSpace(solutionName) &&
            StringGuard.IsNullOrWhiteSpace(solutionPath) &&
            processId is null &&
            StringGuard.IsNullOrWhiteSpace(workspacePath) &&
            StringGuard.IsNullOrWhiteSpace(rootPath))
        {
            return null;
        }

        return new RoutingTarget(
            NormalizeOptional(sessionId),
            NormalizeOptional(solutionName),
            NormalizeOptional(solutionPath),
            processId,
            NormalizeOptional(workspacePath),
            NormalizeOptional(rootPath));
    }
    private static string? NormalizeOptional(string? value)
    {
        return StringGuard.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
    private static bool PathsEqual(string? left, string right)
    {
        if (StringGuard.IsNullOrWhiteSpace(left))
        {
            return false;
        }

        try
        {
            if (Path.IsPathRooted(left) && Path.IsPathRooted(right))
            {
                return string.Equals(Path.GetFullPath(left), Path.GetFullPath(right), StringComparison.OrdinalIgnoreCase);
            }
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
        }

        return string.Equals(left.Trim(), right.Trim(), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(left), Path.GetFileName(right), StringComparison.OrdinalIgnoreCase);
    }
    private static string? GetRoutableWorkspacePath(string? path)
    {
        if (StringGuard.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        try
        {
            return Path.IsPathRooted(path.Trim()) ? path.Trim() : null;
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }
    private static string? GetInferredWorkspacePath(
        string? path,
        string? sessionId,
        string? solutionName,
        string? solutionPath)
    {
        return HasRoutingFields(sessionId, solutionName, solutionPath)
            ? null
            : GetRoutableWorkspacePath(path);
    }
    private static bool HasRoutingFields(
        string? sessionId,
        string? solutionName,
        string? solutionPath,
        int? processId = null,
        string? workspacePath = null,
        string? rootPath = null)
    {
        return !StringGuard.IsNullOrWhiteSpace(sessionId) ||
            !StringGuard.IsNullOrWhiteSpace(solutionName) ||
            !StringGuard.IsNullOrWhiteSpace(solutionPath) ||
            processId is not null ||
            !StringGuard.IsNullOrWhiteSpace(workspacePath) ||
            !StringGuard.IsNullOrWhiteSpace(rootPath);
    }
    private static string? ValidateRequiredPath(string? path)
    {
        if (path is null)
        {
            return MissingRequiredParameter("path");
        }

        return StringGuard.IsNullOrWhiteSpace(path)
            ? "Path is required."
            : null;
    }
    private static string MissingRequiredParameter(string parameterName) =>
        $"Mandatory parameter '{parameterName}' was not provided by the agent.";
    private static string? ValidatePosition(int line, int column)
    {
        if (line < 1)
        {
            return "Line must be greater than zero.";
        }

        return column < 1
            ? "Column must be greater than zero."
            : null;
    }
    private static string? ValidatePosition(int? line, int? column)
    {
        if (line is null)
        {
            return MissingRequiredParameter("line");
        }

        if (column is null)
        {
            return MissingRequiredParameter("column");
        }

        return ValidatePosition(line.Value, column.Value);
    }
    private static string? ValidateRange(
        int startLine,
        int startColumn,
        int endLine,
        int endColumn)
    {
        if (ValidatePosition(startLine, startColumn) is { } startValidation)
        {
            return startValidation;
        }

        if (ValidatePosition(endLine, endColumn) is { } endValidation)
        {
            return endValidation;
        }

        if (endLine < startLine || (endLine == startLine && endColumn < startColumn))
        {
            return "End position must be greater than or equal to start position.";
        }

        return null;
    }
    private static string? ValidateCodePosition(
        string? documentPath,
        int line,
        int column)
    {
        if (StringGuard.IsNullOrWhiteSpace(documentPath))
        {
            return "Document path is required.";
        }

        return ValidatePosition(line, column);
    }

    private static ToolResponse<T> ToToolResponse<T>(
        VsSessionDispatchResult<ToolResponse<T>> dispatch)
    {
        if (!dispatch.Success)
        {
            return new ToolResponse<T>(
                false,
                default,
                dispatch.Message,
                CreateFailureMetadata(dispatch));
        }

        return dispatch.Value ?? ToolResponse<T>.Fail("Visual Studio session returned no response.");
    }

    private static ToolResponse<T> FailWithCode<T>(string message, string errorCode)
    {
        var metadata = new Dictionary<string, string>
        {
            ["error_code"] = errorCode
        };
        AddNextActions(metadata, CreateErrorCodeNextActions(errorCode, message));
        return new ToolResponse<T>(false, default, message, metadata);
    }

    private ToolResponse<T> ToValueToolResponse<T>(
        VsSessionDispatchResult<T> dispatch)
    {
        if (!dispatch.Success)
        {
            if (dispatch.FailureReason == VsSessionDispatchFailureReason.DialogBlocked && dispatch.Session is { } session)
            {
                var state = _runtime.DialogOperations.ModalState(session, dispatch.Dialogs!, dispatch.OperationId);
                object? value = typeof(T) == typeof(DebuggerStateInfo) ? state :
                    typeof(T) == typeof(DebugSnapshotResult) ? new DebugSnapshotResult(state, null, null, null) : null;
                if (value is T modal)
                    return ToolResponse<T>.Ok(modal, dispatch.Message);
            }
            return new ToolResponse<T>(
                false,
                default,
                dispatch.Message,
                CreateFailureMetadata(dispatch));
        }

        if (dispatch.Value is null)
        {
            return ToolResponse<T>.Fail("Visual Studio session returned no response.");
        }

        return ToolResponse<T>.Ok(dispatch.Value);
    }

    private async Task<ToolResponse<T>> DispatchValueAsync<T>(
        string? sessionId,
        string? solutionName,
        string? solutionPath,
        Func<IVisualStudioSessionRpc, CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken,
        string? workspacePath = null,
        string? rootPath = null,
        object? requestPayload = null,
        [CallerMemberName] string toolName = "",
        string? unsupportedByVsixMessage = null,
        bool includeContext = false)
    {
        var stopwatch = Stopwatch.StartNew();
        var target = CreateTarget(
            sessionId,
            solutionName,
            solutionPath,
            workspacePath: GetInferredWorkspacePath(workspacePath, sessionId, solutionName, solutionPath),
            rootPath: rootPath);
        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            target,
            operation,
            cancellationToken);

        var response = ToValueToolResponse(dispatch);
        response = _inspectionResponseFormatter.Format(response, includeContext, dispatch.Session?.SolutionPath);
        if (unsupportedByVsixMessage is not null && dispatch.FailureReason == VsSessionDispatchFailureReason.UnsupportedByVsix)
        {
            var metadata = response.Metadata?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? new Dictionary<string, string>();
            metadata["nextActions"] = unsupportedByVsixMessage;
            response = response with { Message = unsupportedByVsixMessage, Metadata = metadata };
        }
        response = NormalizeActionResponse(response, dispatch.Session?.SessionId, toolName == nameof(CodeActionsRevert));
        stopwatch.Stop();
        AuditToolResult(
            toolName,
            target,
            response.Success,
            dispatch.Session?.SessionId,
            response.Message,
            dispatch.FailureReason.ToString(),
            requestPayload: requestPayload ?? target,
            responsePayload: response,
            duration: stopwatch.Elapsed);
        return response;
    }

    private void AuditToolResult(
        string toolName,
        RoutingTarget? target,
        bool success,
        string? selectedSessionId,
        string? message,
        string? failureReason = null,
        BrokerLogLevel? level = null,
        object? requestPayload = null,
        object? responsePayload = null,
        TimeSpan? duration = null)
    {
        RecordUsageAnalytics(
            toolName,
            success,
            requestPayload,
            responsePayload ?? message,
            duration);

        try
        {
            var effectiveLevel = level ?? (success ? BrokerLogLevel.Info : BrokerLogLevel.Error);
            if (effectiveLevel < _runtime.MinimumLogLevel)
            {
                return;
            }

            _runtime.AuditLog.RecordToolCall(new AuditToolCall(
                TimestampUtc: DateTimeOffset.UtcNow,
                ToolName: ToMcpToolName(toolName),
                Success: success,
                SessionId: selectedSessionId ?? target?.SessionId,
                SolutionName: target?.SolutionName,
                SolutionPath: target?.SolutionPath,
                FailureReason: success ? null : NormalizeFailureReason(failureReason),
                Message: TruncateAuditMessage(message),
                Level: effectiveLevel));
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"NetVsMcp audit logging failed: {ex}");
        }
    }

    private void RecordUsageAnalytics(
        string methodName,
        bool success,
        object? requestPayload,
        object? responsePayload,
        TimeSpan? duration)
    {
        try
        {
            if (!_runtime.UsageAnalyticsEnabled)
            {
                return;
            }

            var toolName = ToMcpToolName(methodName);
            var descriptor = ToolDescriptors.FirstOrDefault(tool => string.Equals(tool.Name, toolName, StringComparison.Ordinal));
            var requestChars = EstimateSerializedChars(requestPayload);
            var responseChars = EstimateSerializedChars(responsePayload);
            var estimatedRequestTokens = EstimateTokens(requestChars);
            var estimatedResponseTokens = EstimateTokens(responseChars);
            _runtime.UsageAnalytics.Record(new ToolUsageRecord(
                TimestampUtc: DateTimeOffset.UtcNow,
                AppVersion: _runtime.Version,
                ToolName: toolName,
                Category: descriptor?.Category ?? BrokerToolCategory.Broker,
                Endpoint: descriptor?.McpEndpointPath ?? McpEndpointRouting.ResolveEndpointPath(toolName),
                Success: success,
                RequestChars: requestChars,
                ResponseChars: responseChars,
                EstimatedRequestTokens: estimatedRequestTokens,
                EstimatedResponseTokens: estimatedResponseTokens,
                EstimatedTotalTokens: estimatedRequestTokens + estimatedResponseTokens,
                DurationMs: duration is null ? 0 : Math.Max(0, (long)Math.Ceiling(duration.Value.TotalMilliseconds))));
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"NetVsMcp usage analytics recording failed: {ex}");
        }
    }

    private static long EstimateSerializedChars(object? payload)
    {
        if (payload is null)
        {
            return 0;
        }

        try
        {
            return JsonSerializer.Serialize(payload, UsageSerializerOptions).Length;
        }
        catch (Exception ex) when (ex is NotSupportedException or JsonException)
        {
            return payload.ToString()?.Length ?? 0;
        }
    }

    private static long EstimateTokens(long characters) =>
        characters <= 0 ? 0 : (long)Math.Ceiling(characters / 4.0);

    private ToolResponse<T> AuditLocalFailure<T>(
        string toolName,
        string? sessionId,
        string? solutionName,
        string? solutionPath,
        string message)
    {
        var target = CreateTarget(sessionId, solutionName, solutionPath);
        AuditToolResult(
            toolName,
            target,
            success: false,
            selectedSessionId: null,
            message,
            failureReason: "InvalidRequest",
            level: BrokerLogLevel.Warning);
        return ToolResponse<T>.Fail(message);
    }

    private ToolResponse<T> AuditBrokerFailure<T>(
        string toolName,
        string message,
        object? requestPayload = null,
        BrokerLogLevel? level = null)
    {
        var response = FailWithCode<T>(message, ToolErrorCodes.BrokerError);
        AuditToolResult(
            toolName,
            null,
            success: false,
            selectedSessionId: null,
            response.Message,
            failureReason: "BrokerFailure",
            level: level,
            requestPayload: requestPayload,
            responsePayload: response);
        return response;
    }

    private ToolResponse<T> AuditBrokerException<T>(
        string toolName,
        Exception exception,
        object? requestPayload = null,
        BrokerLogLevel? level = null) =>
        AuditBrokerFailure<T>(toolName, $"{toolName} failed: {exception.Message}", requestPayload, level: level);

    private static string? NormalizeFailureReason(string? failureReason)
    {
        return StringGuard.IsNullOrWhiteSpace(failureReason) || failureReason == "None"
            ? null
            : failureReason;
    }

    private static bool IsDocumentNotFoundFailure(string? message)
    {
        return !StringGuard.IsNullOrWhiteSpace(message)
            && (message.Contains("Document was not found on disk", StringComparison.OrdinalIgnoreCase)
                || message.Contains("Document was not found in the live Visual Studio workspace", StringComparison.OrdinalIgnoreCase)
                || message.Contains("E_INVALIDARG", StringComparison.OrdinalIgnoreCase));
    }

    private static string? TruncateAuditMessage(string? message)
    {
        const int maxLength = 500;
        if (StringGuard.IsNullOrEmpty(message) || message.Length <= maxLength)
        {
            return message;
        }

        return message[..maxLength];
    }

    private static string ToMcpToolName(string methodName)
    {
        if (StringGuard.IsNullOrWhiteSpace(methodName))
        {
            return "unknown";
        }

        var chars = new List<char>(methodName.Length + 8);
        for (var index = 0; index < methodName.Length; index++)
        {
            var character = methodName[index];
            if (char.IsUpper(character) && index > 0)
            {
                chars.Add('_');
            }

            chars.Add(char.ToLowerInvariant(character));
        }

        return new string([.. chars]);
    }

    private static BrokerToolDescriptor[] CreateToolDescriptors()
    {
        return typeof(BrokerToolService)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static)
            .Select(method => new
            {
                Method = method,
                Tool = method.GetCustomAttribute<McpServerToolAttribute>(),
                Description = method.GetCustomAttribute<DescriptionAttribute>(),
                BrokerMetadata = method.GetCustomAttribute<BrokerToolMetadataAttribute>()
            })
            .Where(entry => entry.Tool is not null)
            .Select(entry =>
            {
                var tool = entry.Tool!;
                var name = StringGuard.IsNullOrWhiteSpace(tool.Name)
                    ? ToMcpToolName(entry.Method.Name)
                    : tool.Name!;
                var description = entry.Description?.Description;
                var brokerMetadata = entry.BrokerMetadata ??
                    throw new InvalidOperationException($"Tool '{name}' is missing [BrokerToolMetadata].");

                return new BrokerToolDescriptor(
                    name,
                    StringGuard.IsNullOrWhiteSpace(description) ? name : description,
                    RequiresVisualStudioSession: brokerMetadata.RequiresVisualStudioSession,
                    Title: StringGuard.IsNullOrWhiteSpace(tool.Title) ? name : tool.Title,
                    ReadOnly: tool.ReadOnly,
                    Destructive: tool.Destructive,
                    Idempotent: tool.Idempotent,
                    OpenWorld: tool.OpenWorld,
                    UseStructuredContent: tool.UseStructuredContent,
                    IconSource: tool.IconSource,
                    Category: brokerMetadata.Category,
                    McpEndpointPath: McpEndpointRouting.ResolveEndpointPath(name));
            })
            .OrderBy(descriptor => descriptor.Name, StringComparer.Ordinal)
            .ToArray();
    }

    internal static IReadOnlyDictionary<string, string> CreateRouteFailureMetadata(RouteResult route)
    {
        var metadata = new Dictionary<string, string>
        {
            ["error_code"] = ToolErrorCodes.SessionRoutingFailed,
            ["failureReason"] = route.FailureReason.ToString()
        };

        AddCandidateMetadata(metadata, route.Candidates);
        AddNextActions(metadata, CreateRouteFailureNextActions(route.FailureReason));
        return metadata;
    }

    internal static IReadOnlyDictionary<string, string> CreateFailureMetadata<T>(
        VsSessionDispatchResult<T> dispatch)
    {
        var metadata = new Dictionary<string, string>
        {
            ["error_code"] = MapDispatchFailureToErrorCode(dispatch.FailureReason),
            ["failureReason"] = dispatch.FailureReason.ToString()
        };

        if (dispatch.Session is not null)
        {
            metadata["sessionId"] = dispatch.Session.SessionId;
        }

        if (dispatch.OperationId is not null)
        {
            metadata["operationId"] = dispatch.OperationId;
            metadata["originalOperationRunning"] = "true";
            metadata["dialogs"] = JsonSerializer.Serialize(dispatch.Dialogs, UsageSerializerOptions);
        }

        if (dispatch.Candidates.Count > 0)
        {
            AddCandidateMetadata(metadata, dispatch.Candidates);
        }

        AddNextActions(metadata, CreateDispatchFailureNextActions(dispatch.FailureReason));
        return metadata;
    }

    internal static string MapDispatchFailureToErrorCode(VsSessionDispatchFailureReason reason)
    {
        return reason switch
        {
            VsSessionDispatchFailureReason.StaleSession or
            VsSessionDispatchFailureReason.MissingConnection => ToolErrorCodes.SessionNotConnected,
            VsSessionDispatchFailureReason.RpcFailure => ToolErrorCodes.RpcFailure,
            VsSessionDispatchFailureReason.UnsupportedByVsix => ToolErrorCodes.UnsupportedByVsix,
            VsSessionDispatchFailureReason.OperationTimedOut => ToolErrorCodes.OperationTimedOut,
            VsSessionDispatchFailureReason.DialogBlocked => ToolErrorCodes.DialogBlocked,
            VsSessionDispatchFailureReason.MutationConflict => ToolErrorCodes.MutationConflict,
            VsSessionDispatchFailureReason.InvalidRequest => ToolErrorCodes.InvalidRequest,
            VsSessionDispatchFailureReason.StaleDebuggerContext => ToolErrorCodes.StaleDebuggerContext,
            VsSessionDispatchFailureReason.StaleAction => ToolErrorCodes.StaleAction,
            VsSessionDispatchFailureReason.FeatureUnavailable => ToolErrorCodes.FeatureUnavailable,
            VsSessionDispatchFailureReason.HistoryUnavailable => ToolErrorCodes.HistoryUnavailable,
            VsSessionDispatchFailureReason.InspectionUnavailable => ToolErrorCodes.InspectionUnavailable,
            _ => ToolErrorCodes.SessionRoutingFailed
        };
    }

    private static string? CreateErrorCodeNextActions(string errorCode, string message)
    {
        return errorCode switch
        {
            ToolErrorCodes.InvalidRequest when TryExtractMissingParameter(message, out var parameter) =>
                $"Retry the tool call with the required `{parameter}` parameter.",
            ToolErrorCodes.InvalidRequest =>
                "Check the tool schema and retry with valid arguments.",
            ToolErrorCodes.BrokerError =>
                "Call `netvs_doctor` and inspect broker logs with `vs_get_logs` if the failure persists.",
            ToolErrorCodes.ProtocolMismatch =>
                "Update or reinstall the NetVsMcp Visual Studio extension so the VSIX and broker use compatible RPC versions.",
            ToolErrorCodes.UnsupportedByVsix =>
                "Reinstall or update the NetVsMcp Visual Studio extension, then restart Visual Studio.",
            ToolErrorCodes.OperationTimedOut =>
                "Check whether Visual Studio is busy or blocked, then retry; use a narrower target or smaller request when possible.",
            ToolErrorCodes.SessionNotConnected =>
                "Call `vs_list_sessions` to confirm the target session is connected, then retry with `sessionId` or reopen Visual Studio.",
            ToolErrorCodes.SessionRoutingFailed =>
                "Call `vs_list_sessions`, then retry with `sessionId`, `solutionPath`, or `solutionName`.",
            ToolErrorCodes.RpcFailure or ToolErrorCodes.VisualStudioError =>
                "Check Visual Studio for modal dialogs or extension errors; call `vs_get_logs` if the failure persists.",
            _ => null
        };
    }

    private static string CreateRouteFailureNextActions(RouteFailureReason reason)
    {
        return reason switch
        {
            RouteFailureReason.NoRegisteredSessions =>
                "Open Visual Studio with the NetVsMcp extension enabled, then call `vs_list_sessions` or `netvs_doctor`.",
            RouteFailureReason.Ambiguous =>
                "Call `vs_list_sessions`, choose the intended session, then retry with `sessionId`, `solutionPath`, or `solutionName`.",
            RouteFailureReason.SessionNotFound =>
                "Call `vs_list_sessions` to get current session IDs, then retry with a valid `sessionId`.",
            RouteFailureReason.ProcessIdNotFound =>
                "Call `vs_list_sessions` to get current process IDs, then retry with a valid `sessionId`.",
            RouteFailureReason.SolutionPathNotFound =>
                "Call `vs_list_sessions` to inspect open solution paths, then retry with the exact `solutionPath`.",
            RouteFailureReason.SolutionNameNotFound =>
                "Call `vs_list_sessions` to inspect open solution names, then retry with the exact `solutionName` or `sessionId`.",
            RouteFailureReason.WorkspacePathNotFound =>
                "Call `vs_list_sessions` to inspect open solutions, then retry with an explicit `solutionPath`, `sessionId`, or `solutionName`.",
            _ =>
                "Call `vs_list_sessions`, then retry with explicit routing fields."
        };
    }

    private static string CreateDispatchFailureNextActions(VsSessionDispatchFailureReason reason)
    {
        return reason switch
        {
            VsSessionDispatchFailureReason.StaleDebuggerContext =>
                "Read debug_status or debug_snapshot for the current generation and stopId, then repeat only the inspection against that context. Do not replay an execution command.",
            VsSessionDispatchFailureReason.StaleAction =>
                "List code actions again for the current source, review a fresh preview, and use its new actionId. Do not replay an expired or previously applied action.",
            VsSessionDispatchFailureReason.FeatureUnavailable =>
                "Inspect the returned unsupported reason; choose a supported engine/backend alternative rather than retrying the same unsupported query.",
            VsSessionDispatchFailureReason.HistoryUnavailable =>
                "The requested result is unknown, expired, evicted, or lost after restart. Reconcile current IDE/test state; do not replay a mutation merely to recover its output.",
            VsSessionDispatchFailureReason.InspectionUnavailable =>
                "Read debug_status or use debug_wait_for_break for bounded read-only frame readiness. Use include: [] for state-only inspection. The engine may not expose frames for this pause; do not replay Continue, Step, launch, or attach.",
            VsSessionDispatchFailureReason.InvalidRequest =>
                "Correct the invalid arguments described in the message and retry using the tool schema.",
            VsSessionDispatchFailureReason.MutationConflict =>
                "Inspect session_automation_control and the original operation status. Wait for active work to finish or resume paused automation before retrying. No new command was sent.",
            VsSessionDispatchFailureReason.DialogBlocked =>
                "Read the returned dialogs, choose an enabled button consistent with the user's task, and call dialog_respond with its dialogId, buttonId, and sessionId. Then call debug_status with sessionId and operationId to inspect the original outcome. Do not repeat the original command. Call dialog_list only if the dialog changed or its IDs are rejected.",
            VsSessionDispatchFailureReason.NoRegisteredSessions =>
                "Open Visual Studio with the NetVsMcp extension enabled, then call `vs_list_sessions` or `netvs_doctor`.",
            VsSessionDispatchFailureReason.AmbiguousTarget =>
                "Call `vs_list_sessions`, choose the intended session, then retry with `sessionId`, `solutionPath`, or `solutionName`.",
            VsSessionDispatchFailureReason.SessionNotFound =>
                "Call `vs_list_sessions` to get current sessions, then retry with a valid `sessionId`, `solutionPath`, or `solutionName`.",
            VsSessionDispatchFailureReason.SolutionPathNotFound =>
                "Call `vs_list_sessions` to inspect open solution paths, then retry with the exact `solutionPath`.",
            VsSessionDispatchFailureReason.SolutionNameNotFound =>
                "Call `vs_list_sessions` to inspect open solution names, then retry with the exact `solutionName` or `sessionId`.",
            VsSessionDispatchFailureReason.StaleSession =>
                "Call `vs_list_sessions` to choose a connected session, or reopen Visual Studio if the target session has exited.",
            VsSessionDispatchFailureReason.MissingConnection =>
                "Call `vs_list_sessions` to confirm the session is connected; if it remains disconnected, restart Visual Studio or run `netvs_doctor`.",
            VsSessionDispatchFailureReason.UnsupportedByVsix =>
                "Reinstall or update the NetVsMcp Visual Studio extension, then restart Visual Studio.",
            VsSessionDispatchFailureReason.OperationTimedOut =>
                "Check whether Visual Studio is busy or blocked, then retry; use a narrower target or smaller request when possible.",
            VsSessionDispatchFailureReason.RpcFailure =>
                "Check Visual Studio for modal dialogs or extension errors; call `vs_get_logs` if the failure persists.",
            _ =>
                "Call `vs_list_sessions`, then retry with explicit routing fields."
        };
    }

    private static void AddNextActions(IDictionary<string, string> metadata, string? nextActions)
    {
        if (!StringGuard.IsNullOrWhiteSpace(nextActions))
        {
            metadata["nextActions"] = nextActions;
        }
    }

    private static bool TryExtractMissingParameter(string message, out string parameter)
    {
        var match = Regex.Match(message, @"(?:Mandatory parameter|Parameter) '([^']+)'", RegexOptions.IgnoreCase);
        if (match.Success)
        {
            parameter = match.Groups[1].Value;
            return true;
        }

        parameter = string.Empty;
        return false;
    }

    private static void AddCandidateMetadata(
        IDictionary<string, string> metadata,
        IReadOnlyCollection<VsSessionInfo> candidates)
    {
        if (candidates.Count == 0)
        {
            return;
        }

        metadata["candidateCount"] = candidates.Count.ToString();
        metadata["candidateSessionIds"] = string.Join(",", candidates.Select(candidate => candidate.SessionId));
        metadata["candidateProcessIds"] = string.Join(",", candidates.Select(candidate => candidate.ProcessId));
        metadata["candidateSolutionNames"] = string.Join(",", candidates.Select(candidate => candidate.SolutionName ?? string.Empty));
        metadata["candidateSolutionPaths"] = string.Join("|", candidates.Select(candidate => candidate.SolutionPath ?? string.Empty));
        metadata["candidateActiveWindow"] = string.Join(",", candidates.Select(candidate => candidate.IsActiveWindow.ToString()));
        metadata["candidateLastSeenUtc"] = string.Join(",", candidates.Select(candidate => candidate.LastSeenUtc.ToString("O")));
    }
}

public sealed record BrokerPing(
    DateTimeOffset ServerTimeUtc,
    bool IsRunning,
    string McpEndpoint,
    string PipeName,
    TimeSpan Uptime,
    int RegisteredSessionCount,
    VsSessionStatus? TargetSession);
