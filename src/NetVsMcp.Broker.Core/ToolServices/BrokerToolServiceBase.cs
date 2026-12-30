using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using NetVsMcp.Broker.Analytics;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Automation;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Logging;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Projects;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices;

internal abstract class BrokerToolServiceBase
{
    protected BrokerToolServiceBase(BrokerRuntime runtime, IInspectionResponseFormatter formatter, DialogAutomationCoordinator? dialogs = null)
    {
        _runtime = runtime;
        _dialogs = dialogs ?? runtime.Dialogs;
        _inspectionResponseFormatter = formatter;
    }
    protected const string DocumentPathParameterDescription = "Solution-relative or absolute path; use forward slashes.";

    protected const string PathParameterDescription = "Use the argument name path, not documentPath. Solution-relative or absolute path; use forward slashes.";

    protected const string OptionalDocumentPathParameterDescription = "Optional solution-relative or absolute path; use forward slashes.";

    protected const string DocumentPathsParameterDescription = "Solution-relative or absolute paths; use forward slashes.";

    protected const string LineParameterDescription = "1-based line number.";

    protected const string ColumnParameterDescription = "1-based column number.";

    protected static readonly JsonSerializerOptions UsageSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };


    protected static readonly VsCapability[] VisualStudioCapabilities =
    [
        VsCapability.Editor,
        VsCapability.Navigation,
        VsCapability.Build,
        VsCapability.Debugger,
        VsCapability.Diagnostics,
        VsCapability.Tests,
        VsCapability.ProjectSystem
    ];


    protected readonly BrokerRuntime _runtime;

    protected readonly DialogAutomationCoordinator _dialogs;

    protected readonly IInspectionResponseFormatter _inspectionResponseFormatter;


    protected const string SessionSelectorDescription = "Session ID, exact solution name, or full solution path. Omit for normal active/single-session routing. Ambiguous matches require a unique session ID.";

    // Opt-in adapter: tools can migrate independently while legacy routing remains unchanged.
    protected Task<ToolResponse<T>> WithSessionSelector<T>(string? session, Func<string?, Task<ToolResponse<T>>> operation)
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

    protected static RoutingTarget? CreateTarget(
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

    protected static string? NormalizeOptional(string? value)
    {
        return StringGuard.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    protected static bool PathsEqual(string? left, string right)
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

    protected static string? GetRoutableWorkspacePath(string? path)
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

    protected static string? GetInferredWorkspacePath(
        string? path,
        string? sessionId,
        string? solutionName,
        string? solutionPath)
    {
        return HasRoutingFields(sessionId, solutionName, solutionPath)
            ? null
            : GetRoutableWorkspacePath(path);
    }

    protected static bool HasRoutingFields(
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

    protected static string? ValidateRequiredPath(string? path)
    {
        if (path is null)
        {
            return MissingRequiredParameter("path");
        }

        return StringGuard.IsNullOrWhiteSpace(path)
            ? "Path is required."
            : null;
    }

    protected static string MissingRequiredParameter(string parameterName) =>
        $"Mandatory parameter '{parameterName}' was not provided by the agent.";

    protected static string? ValidatePosition(int line, int column)
    {
        if (line < 1)
        {
            return "Line must be greater than zero.";
        }

        return column < 1
            ? "Column must be greater than zero."
            : null;
    }

    protected static string? ValidatePosition(int? line, int? column)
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

    protected static string? ValidateRange(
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

    protected static string? ValidateCodePosition(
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


    protected static ToolResponse<T> ToToolResponse<T>(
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


    protected static ToolResponse<T> FailWithCode<T>(string message, string errorCode)
    {
        var metadata = new Dictionary<string, string>
        {
            ["error_code"] = errorCode
        };
        AddNextActions(metadata, CreateErrorCodeNextActions(errorCode, message));
        return new ToolResponse<T>(false, default, message, metadata);
    }


    protected ToolResponse<T> ToValueToolResponse<T>(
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


    protected async Task<ToolResponse<T>> DispatchValueAsync<T>(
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
        bool includeContext = false,
        string? noValueMessage = null,
        string noValueErrorCode = ToolErrorCodes.FeatureUnavailable)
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

        var response = noValueMessage is not null && dispatch.Success && dispatch.Value is null
            ? FailWithCode<T>(noValueMessage, noValueErrorCode)
            : ToValueToolResponse(dispatch);
        response = _inspectionResponseFormatter.Format(response, includeContext, dispatch.Session?.SolutionPath);
        if (unsupportedByVsixMessage is not null && dispatch.FailureReason == VsSessionDispatchFailureReason.UnsupportedByVsix)
        {
            var metadata = response.Metadata?.ToDictionary(pair => pair.Key, pair => pair.Value) ?? new Dictionary<string, string>();
            metadata["nextActions"] = unsupportedByVsixMessage;
            response = response with { Message = unsupportedByVsixMessage, Metadata = metadata };
        }
        response = NormalizeActionResponse(response, dispatch.Session?.SessionId, toolName == nameof(BrokerToolService.CodeActionsRevert));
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


    protected void AuditToolResult(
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


    protected void RecordUsageAnalytics(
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
            var descriptor = BrokerToolService.DiscoveryDescriptors.FirstOrDefault(tool => string.Equals(tool.Name, toolName, StringComparison.Ordinal));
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


    protected static long EstimateSerializedChars(object? payload)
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


    protected static long EstimateTokens(long characters) =>
        characters <= 0 ? 0 : (long)Math.Ceiling(characters / 4.0);


    protected ToolResponse<T> AuditLocalFailure<T>(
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


    protected ToolResponse<T> AuditBrokerFailure<T>(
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


    protected ToolResponse<T> AuditBrokerException<T>(
        string toolName,
        Exception exception,
        object? requestPayload = null,
        BrokerLogLevel? level = null)
    {
        if (exception is not ArgumentException)
            return AuditBrokerFailure<T>(toolName, $"{toolName} failed: {exception.Message}", requestPayload, level: level);

        // An argument the broker rejects is the caller's mistake, not a broker fault: report it as invalid_request.
        var response = FailWithCode<T>(exception.Message, ToolErrorCodes.InvalidRequest);
        AuditToolResult(
            toolName,
            null,
            success: false,
            selectedSessionId: null,
            response.Message,
            failureReason: "InvalidRequest",
            level: BrokerLogLevel.Warning,
            requestPayload: requestPayload,
            responsePayload: response);
        return response;
    }


    protected static string? NormalizeFailureReason(string? failureReason)
    {
        return StringGuard.IsNullOrWhiteSpace(failureReason) || failureReason == "None"
            ? null
            : failureReason;
    }


    protected static bool IsDocumentNotFoundFailure(string? message)
    {
        return !StringGuard.IsNullOrWhiteSpace(message)
            && (message.Contains("Document was not found on disk", StringComparison.OrdinalIgnoreCase)
                || message.Contains("Document was not found in the live Visual Studio workspace", StringComparison.OrdinalIgnoreCase)
                || message.Contains("E_INVALIDARG", StringComparison.OrdinalIgnoreCase));
    }


    protected static string? TruncateAuditMessage(string? message)
    {
        const int maxLength = 500;
        if (StringGuard.IsNullOrEmpty(message) || message.Length <= maxLength)
        {
            return message;
        }

        return message[..maxLength];
    }


    protected static string ToMcpToolName(string methodName)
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


    protected static string? CreateErrorCodeNextActions(string errorCode, string message)
    {
        return errorCode switch
        {
            ToolErrorCodes.InvalidRequest when TryExtractMissingParameter(message, out var parameter) =>
                $"Retry the tool call with the required `{parameter}` parameter.",
            ToolErrorCodes.InvalidRequest =>
                "Check the tool schema and retry with valid arguments.",
            ToolErrorCodes.BrokerError =>
                "Call `netvs_doctor` and inspect NetVsMcp logs with `vs_get_logs` if the failure persists.",
            ToolErrorCodes.ProtocolMismatch =>
                "Check netvs_doctor for incompatible participating Visual Studio sessions and their RPC versions.",
            ToolErrorCodes.UnsupportedByVsix =>
                "The requested capability is unavailable in this session. Inspect netvs_doctor and vs_get_logs for details.",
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


    protected static string CreateRouteFailureNextActions(RouteFailureReason reason)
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


    protected static string CreateDispatchFailureNextActions(VsSessionDispatchFailureReason reason)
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
                "The requested capability is unavailable in this session. Inspect netvs_doctor and vs_get_logs for details.",
            VsSessionDispatchFailureReason.OperationTimedOut =>
                "Check whether Visual Studio is busy or blocked, then retry; use a narrower target or smaller request when possible.",
            VsSessionDispatchFailureReason.RpcFailure =>
                "Check Visual Studio for modal dialogs or extension errors; call `vs_get_logs` if the failure persists.",
            _ =>
                "Call `vs_list_sessions`, then retry with explicit routing fields."
        };
    }


    protected static void AddNextActions(IDictionary<string, string> metadata, string? nextActions)
    {
        if (!StringGuard.IsNullOrWhiteSpace(nextActions))
        {
            metadata["nextActions"] = nextActions;
        }
    }


    protected static bool TryExtractMissingParameter(string message, out string parameter)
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


    protected static void AddCandidateMetadata(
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


    protected static ToolResponse<T> NormalizeActionResponse<T>(ToolResponse<T> response, string? sessionId, bool recovery)
    {
        if (!response.Success)
        {
            if (recovery && response.Metadata?.GetValueOrDefault("error_code") == ToolErrorCodes.StaleAction)
            {
                var metadata = response.Metadata.ToDictionary(p => p.Key, p => p.Value);
                metadata["nextActions"] = "Inspect current buffers and recorded document versions. The receipt expired, was used, or conflicts with later work. Do not replay recovery or use broad IDE undo.";
                return response with { Metadata = metadata };
            }
            return response;
        }
        if (response.Value is DebuggerStateInfo { BuildErrors.Canceled: true })
            return response with { Success = false,
                Message = "The build was canceled, so nothing was started.",
                Metadata = new Dictionary<string, string>
                {
                    ["error_code"] = ToolErrorCodes.BuildCanceled,
                    ["sessionId"] = sessionId ?? string.Empty,
                    ["nextActions"] = "Call debug_start again if the program should still start."
                } };
        if (response.Value is DebuggerStateInfo { BuildErrors: { } buildErrors })
            return response with { Success = false,
                Message = "The build failed, so nothing was started." + (buildErrors.Unavailable is null ? string.Empty : " " + buildErrors.Unavailable),
                Metadata = new Dictionary<string, string>
                {
                    ["error_code"] = ToolErrorCodes.BuildFailed,
                    ["sessionId"] = sessionId ?? string.Empty,
                    ["nextActions"] = buildErrors.Items.Count > 0
                        ? "Fix the listed errors, then call debug_start again."
                        : "Read the Build pane with output_read, then call debug_start again."
                } };
        if (response.Value is not CodeActionsApplyResult { Success: false } value) return response;
        var code = value.Outcome switch
        {
            "unsupported" => ToolErrorCodes.FeatureUnavailable,
            "failedWithChanges" => "partial_application",
            "unknown" => ToolErrorCodes.OutcomeUnknown,
            _ => "action_rejected"
        };
        return response with { Success = false, Message = value.Message,
            Metadata = new Dictionary<string, string>
            {
                ["error_code"] = code,
                ["sessionId"] = sessionId ?? string.Empty,
                ["nextActions"] = value.RecoveryId is not null
                    ? "Review observed changes and versions. If reverting the verified owned changes is intended, call code_actions_revert with recoveryId and the same session. Do not repeat the original apply."
                    : "Inspect current live buffers and returned versions before planning another change. Do not repeat a consumed action ID or blindly undo developer work."
            } };
    }

    protected Task<ToolResponse<AutomationResult>> DispatchAutomation(
        string toolName,
        string? target,
        string? selector,
        string? url,
        string? text,
        int? x,
        int? y,
        int? width,
        int? height,
        int timeoutMilliseconds,
        string? sessionId,
        string? solutionName,
        string? solutionPath,
        Func<IVisualStudioSessionRpc, AutomationRequest, CancellationToken, Task<AutomationResult>> operation,
        CancellationToken cancellationToken)
    {
        if (timeoutMilliseconds <= 0)
        {
            return Task.FromResult(FailWithCode<AutomationResult>("Timeout must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new AutomationRequest
        {
            ToolName = toolName,
            Target = target,
            Selector = selector,
            Url = url,
            Text = text,
            X = x,
            Y = y,
            Width = width,
            Height = height,
            TimeoutMilliseconds = timeoutMilliseconds
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => operation(connection, request, ct),
            cancellationToken,
            requestPayload: request);
    }


    protected static string? ValidateSelector(string? selector)
    {
        return string.IsNullOrWhiteSpace(selector)
            ? "Selector is required."
            : null;
    }

    protected const string DialogSessionDescription = "VS session ID from vs_list_sessions or blocked metadata.sessionId. Keep it for dialog listing/responses, especially with multiple instances. Omit for normal active/single-session routing.";

    protected const string DialogSolutionNameDescription = "Open solution name when sessionId is omitted. Ambiguous names require sessionId or full solutionPath.";

    protected const string DialogSolutionPathDescription = "Absolute open .sln/.slnx path when sessionId is omitted. Use forward slashes, e.g. D:/Work/App/App.slnx.";

    protected Task<ToolResponse<T>> DispatchDebugValueAsync<T>(string? sessionId, string? solutionName, string? solutionPath,
        Func<IVisualStudioSessionRpc, VsSessionInfo, CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken, [CallerMemberName] string toolName = "", string? unsupportedByVsixMessage = null, bool includeContext = false)
    {
        var target = CreateTarget(sessionId, solutionName, solutionPath);
        var route = _runtime.Sessions.Resolve(target);
        if (!route.Success || route.Session is null)
        {
            var response = new ToolResponse<T>(false, default, route.Message, CreateRouteFailureMetadata(route));
            AuditToolResult(toolName, target, false, null, response.Message, responsePayload: response);
            return Task.FromResult(response);
        }
        var session = route.Session;
        return DispatchValueAsync(session.SessionId, null, null,
            (connection, ct) => operation(connection, session, ct), cancellationToken, toolName: toolName, unsupportedByVsixMessage: unsupportedByVsixMessage, includeContext: includeContext);
    }


    protected static string ExtractSnippet(string text, int centerLine, int contextLines)
    {
        var lines = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n').Split('\n');
        if (lines.Length == 0)
        {
            return string.Empty;
        }

        var start = Math.Max(1, centerLine - contextLines);
        var end = Math.Min(lines.Length, centerLine + contextLines);
        return string.Join(
            Environment.NewLine,
            Enumerable.Range(start, end - start + 1)
                .Select(lineNumber => $"{lineNumber}: {lines[lineNumber - 1]}"));
    }


    protected static string ResolveSearchRoot(string? rootPath, SolutionInfoResult solution)
    {
        var candidate = NormalizeOptional(rootPath);
        if (candidate is not null && !Path.IsPathRooted(candidate) && !string.IsNullOrWhiteSpace(solution.Path))
        {
            var solutionDirectory = Path.GetDirectoryName(solution.Path);
            if (!string.IsNullOrWhiteSpace(solutionDirectory))
            {
                candidate = Path.Combine(solutionDirectory, candidate);
            }
        }

        if (candidate is null && !string.IsNullOrWhiteSpace(solution.Path))
        {
            candidate = Path.GetDirectoryName(solution.Path);
        }

        if (string.IsNullOrWhiteSpace(candidate))
        {
            throw new DirectoryNotFoundException("A root path or routed solution path is required.");
        }

        var fullPath = Path.GetFullPath(candidate);
        if (!Directory.Exists(fullPath))
        {
            throw new DirectoryNotFoundException($"Root path '{fullPath}' does not exist.");
        }

        return fullPath;
    }

    protected const string TestBackendDescription = "cli (default; alias dotnet-cli) runs dotnet test outside Test Explorer. test-explorer requires supported IDE APIs/a built test project and updates Test Explorer UI/results. Explicit Test Explorer requests never fall back to CLI.";

    protected const string TestProjectDescription = "Project name: required for Test Explorer/test_debug; optional for CLI discovery/runs.";

    protected const string TestFilterDescription = "CLI: dotnet test --filter expression. Test Explorer: discovered id:<testId> or exact case-sensitive fullyQualifiedName (may match multiple parameterized cases). Cross-source/framework or non-unique ID selectors are rejected.";


    protected static bool ValidTestBackend(string? backend) => backend is null or "cli" or "dotnet-cli" or "test-explorer";

}
