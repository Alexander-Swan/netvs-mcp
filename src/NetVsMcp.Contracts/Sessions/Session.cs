using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;

namespace NetVsMcp.Contracts.Sessions;

/// <summary>Capability families a VS session can advertise support for during registration/heartbeat.</summary>
public enum VsCapability
{
    Editor,
    Navigation,
    Build,
    Debugger,
    Diagnostics,
    Tests,
    ProjectSystem
}

/// <summary>Liveness classification the broker assigns to a registered VS session based on heartbeat recency.</summary>
public enum SessionHealth
{
    Unknown,
    Connected,
    /// <summary>Heartbeats have stopped but the session hasn't been removed yet.</summary>
    Stale,
    Disconnected
}

/// <summary>Snapshot of a registered VS session as known to the broker.</summary>
public sealed record VsSessionInfo(
    string SessionId,
    int ProcessId,
    string? VisualStudioVersion,
    string? Edition,
    string? SolutionName,
    string? SolutionPath,
    string? ActiveDocument,
    DebuggerMode DebuggerMode,
    bool IsActiveWindow,
    DateTimeOffset LastSeenUtc,
    IReadOnlyCollection<VsCapability> Capabilities,
    string? VsixVersion = null);

public sealed record VsLaunchInstanceResult(
    bool Success,
    string? Message,
    int? ProcessId,
    VsSessionInfo? Session,
    string? OwnershipToken = null);

public sealed record VsCloseInstanceResult(int ProcessId, string Outcome, bool ExitObserved, string? Message = null);

public sealed record VsOwnedInstance(string OwnershipToken, int ProcessId, DateTimeOffset StartedUtc);

/// <summary>Payload a VSIX instance sends when first registering with the broker.</summary>
public sealed record VsSessionRegistration(
    string SessionId,
    int ProcessId,
    string? VisualStudioVersion,
    string? Edition,
    string? SolutionName,
    string? SolutionPath,
    string? ActiveDocument,
    DebuggerMode DebuggerMode,
    bool IsActiveWindow,
    IReadOnlyCollection<VsCapability> Capabilities,
    /// <summary>Only the major component is validated; see <see cref="VsRpcProtocol"/>.</summary>
    string? ProtocolVersion = VsRpcProtocol.CurrentVersion,
    string? VsixVersion = null,
    /// <summary>The events so far, so that they can be read as soon as the session is listed. Null from older extensions.</summary>
    VsEventBatch? Events = null);

/// <summary>Payload a VSIX instance sends on each heartbeat to refresh its session state. <see cref="Capabilities"/> null means "unchanged".</summary>
public sealed record VsSessionUpdate(
    string SessionId,
    string? SolutionName,
    string? SolutionPath,
    string? ActiveDocument,
    DebuggerMode DebuggerMode,
    bool IsActiveWindow,
    IReadOnlyCollection<VsCapability>? Capabilities = null,
    string? ProtocolVersion = VsRpcProtocol.CurrentVersion);

public sealed record VsSessionStatus(
    VsSessionInfo Session,
    SessionHealth Health,
    /// <summary>Time since the session's last heartbeat, used to derive <see cref="Health"/>.</summary>
    TimeSpan Age);

/// <summary>Top-level status payload shown in the extension's management window and returned by <c>vs_get_status</c>.</summary>
public sealed record BrokerStatus(
    bool IsRunning,
    string McpEndpoint,
    string PipeName,
    DateTimeOffset StartedUtc,
    string Version,
    IReadOnlyCollection<VsSessionStatus> Sessions);
