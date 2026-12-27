namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>console_get_info</c>.</summary>
internal sealed class ConsoleGetInfo(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "console_get_info",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>console_read</c>.</summary>
internal sealed class ConsoleRead(
    string? target = null,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "console_read",
        ("target", target),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>console_send</c>.</summary>
internal sealed class ConsoleSend(
    string text,
    string? target = null,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "console_send",
        ("text", text),
        ("target", target),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
