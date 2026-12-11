using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Contracts.Routing;

/// <summary>Why <see cref="RouteResult"/> failed to resolve a target VS session for a tool call.</summary>
public enum RouteFailureReason
{
    None,
    /// <summary>No VS session is currently registered with the broker at all.</summary>
    NoRegisteredSessions,
    SessionNotFound,
    ProcessIdNotFound,
    SolutionPathNotFound,
    SolutionNameNotFound,
    WorkspacePathNotFound,
    /// <summary>More than one candidate session matched the routing target and none could be preferred.</summary>
    Ambiguous
}

/// <summary>
/// Single source of truth for which MCP HTTP endpoint serves a given tool. The broker splits
/// its tool surface across "/mcp" (the default) and "/mcp-wu" (opt-in debuggee UI/browser
/// automation) to keep the default tool list smaller; every place that needs to know which
/// endpoint a tool lives on (session filtering, get_help reporting, guide
/// metadata) should go through this instead of re-deriving the prefix rule independently.
/// </summary>
public static class McpEndpointRouting
{
    public const string DefaultEndpointPath = "/mcp";
    public const string WebAutomationEndpointPath = "/mcp-wu";

    public static bool IsWebAutomationTool(string toolName) =>
        toolName.StartsWith("ui_", StringComparison.Ordinal) ||
        toolName.StartsWith("web_", StringComparison.Ordinal);

    public static string ResolveEndpointPath(string toolName) =>
        IsWebAutomationTool(toolName) ? WebAutomationEndpointPath : DefaultEndpointPath;
}

/// <summary>
/// Identifies which VS session a tool call should be routed to. All members are optional; when
/// none are set, the broker falls back to auto-selection heuristics (single session, active window).
/// </summary>
public sealed record RoutingTarget(
    string? SessionId = null,
    string? SolutionName = null,
    string? SolutionPath = null,
    int? ProcessId = null,
    string? WorkspacePath = null,
    string? RootPath = null);

/// <summary>Result of resolving a <see cref="RoutingTarget"/> to a concrete VS session.</summary>
public sealed record RouteResult(
    bool Success,
    VsSessionInfo? Session,
    RouteFailureReason FailureReason,
    string? Message,
    /// <summary>Populated only for <see cref="RouteFailureReason.Ambiguous"/>, listing every session that matched.</summary>
    IReadOnlyCollection<VsSessionInfo> Candidates)
{
    public static RouteResult Found(VsSessionInfo session) =>
        new(true, session, RouteFailureReason.None, null, Array.Empty<VsSessionInfo>());

    public static RouteResult Failed(
        RouteFailureReason reason,
        string message,
        IReadOnlyCollection<VsSessionInfo>? candidates = null) =>
        new(false, null, reason, message, candidates ?? Array.Empty<VsSessionInfo>());
}
