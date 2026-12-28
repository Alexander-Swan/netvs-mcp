namespace NetVsMcp.Contracts.Protocol;

/// <summary>
/// Version of the broker/VSIX registration RPC contract. Only the major version is enforced as a
/// hard mismatch (see <c>BrokerRegistrationRpcService</c>); the minor version is informational.
/// </summary>
public static class VsRpcProtocol
{
    public const string CurrentVersion = "1.2";
    public const int CurrentMajorVersion = 1;
}

/// <summary>Stable machine-readable error codes returned in tool failure responses, for callers that branch on error type rather than message text.</summary>
public static class ToolErrorCodes
{
    public const string InvalidRequest = "invalid_request";
    public const string SessionRoutingFailed = "session_routing_failed";
    public const string SessionNotConnected = "session_not_connected";
    public const string RpcFailure = "rpc_failure";
    public const string ProtocolMismatch = "protocol_mismatch";
    public const string ToolNotImplemented = "tool_not_implemented";
    public const string BrokerError = "broker_error";
    /// <summary>The VS-side capability service recognized the request but the installed VS/extension version doesn't support it.</summary>
    public const string UnsupportedByVsix = "unsupported_by_vsix";
    public const string VisualStudioError = "visual_studio_error";
    public const string OperationTimedOut = "operation_timed_out";
    public const string DialogBlocked = "dialog_blocked";
    public const string MutationConflict = "mutation_conflict";
    public const string StaleDebuggerContext = "stale_debugger_context";
    public const string StaleAction = "stale_action";
    public const string StaleDocument = "stale_document";
    public const string FeatureUnavailable = "feature_unavailable";
    public const string HistoryUnavailable = "history_unavailable";
    public const string InspectionUnavailable = "inspection_unavailable";
    public const string OutcomeUnknown = "outcome_unknown";
    /// <summary>The build before a debug start failed; nothing was started.</summary>
    public const string BuildFailed = "build_failed";
    /// <summary>The build before a debug start was canceled; nothing was started.</summary>
    public const string BuildCanceled = "build_canceled";
}

/// <summary>Generic success/failure envelope used by broker&lt;-&gt;VSIX RPC methods that don't return a payload.</summary>
public sealed record ToolResponse(
    bool Success,
    string? Message = null,
    IReadOnlyDictionary<string, string>? Metadata = null)
{
    public static ToolResponse Ok(string? message = null) => new(true, message);

    public static ToolResponse Fail(string message) => new(false, message);
}

/// <summary>Generic success/failure envelope carrying a typed payload; <see cref="Value"/> is default when <see cref="Success"/> is false.</summary>
public sealed record ToolResponse<T>(
    bool Success,
    T? Value,
    string? Message = null,
    IReadOnlyDictionary<string, string>? Metadata = null)
{
    public static ToolResponse<T> Ok(T value, string? message = null) => new(true, value, message);

    public static ToolResponse<T> Fail(string message) => new(false, default, message);
}
