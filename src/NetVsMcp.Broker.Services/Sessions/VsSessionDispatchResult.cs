using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Automation;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Broker.Services;

public enum VsSessionDispatchFailureReason
{
    None,
    NoRegisteredSessions,
    SessionNotFound,
    SolutionPathNotFound,
    SolutionNameNotFound,
    AmbiguousTarget,
    StaleSession,
    MissingConnection,
    RpcFailure,
    UnsupportedByVsix,
    OperationTimedOut,
    DialogBlocked,
    MutationConflict,
    InvalidRequest,
    StaleDebuggerContext,
    StaleAction,
    FeatureUnavailable,
    HistoryUnavailable,
    InspectionUnavailable
}

public sealed record VsSessionDispatchResult<T>(
    bool Success,
    T? Value,
    VsSessionInfo? Session,
    VsSessionDispatchFailureReason FailureReason,
    string? Message,
    IReadOnlyCollection<VsSessionInfo> Candidates)
{
    public string? OperationId { get; init; }
    public IReadOnlyList<DialogInfo>? Dialogs { get; init; }

    public static VsSessionDispatchResult<T> Ok(VsSessionInfo session, T value) =>
        new(true, value, session, VsSessionDispatchFailureReason.None, null, Array.Empty<VsSessionInfo>());

    public static VsSessionDispatchResult<T> Failed(
        VsSessionDispatchFailureReason reason,
        string message,
        VsSessionInfo? session = null,
        IReadOnlyCollection<VsSessionInfo>? candidates = null) =>
        new(false, default, session, reason, message, candidates ?? Array.Empty<VsSessionInfo>());
}
