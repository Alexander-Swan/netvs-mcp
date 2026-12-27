namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>dialog_list</c>.</summary>
internal sealed class DialogList(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall("dialog_list", ("sessionId", sessionId), ("solutionName", solutionName), ("solutionPath", solutionPath));

/// <summary>Calls <c>dialog_respond</c>.</summary>
internal sealed class DialogRespond(
    string dialogId,
    string buttonId,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "dialog_respond",
        ("dialogId", dialogId),
        ("buttonId", buttonId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
