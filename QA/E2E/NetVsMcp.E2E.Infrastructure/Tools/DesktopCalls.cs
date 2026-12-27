namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>ui_capture_region</c>.</summary>
internal sealed class UiCaptureRegion(
    Number x,
    Number y,
    Number width,
    Number height,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_capture_region",
        ("x", x),
        ("y", y),
        ("width", width),
        ("height", height),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_capture_window</c>.</summary>
internal sealed class UiCaptureWindow(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_capture_window",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_click</c>.</summary>
internal sealed class UiClick(
    string selector,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_click",
        ("selector", selector),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_double_click</c>.</summary>
internal sealed class UiDoubleClick(
    string selector,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_double_click",
        ("selector", selector),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_drag</c>.</summary>
internal sealed class UiDrag(
    string selector,
    Number x,
    Number y,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_drag",
        ("selector", selector),
        ("x", x),
        ("y", y),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_find_elements</c>.</summary>
internal sealed class UiFindElements(
    string? selector = null,
    string? target = null,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_find_elements",
        ("selector", selector),
        ("target", target),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_get_element</c>.</summary>
internal sealed class UiGetElement(
    string? selector = null,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_get_element",
        ("selector", selector),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_get_tree</c>.</summary>
internal sealed class UiGetTree(
    string? target = null,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_get_tree",
        ("target", target),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_invoke</c>.</summary>
internal sealed class UiInvoke(
    string selector,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_invoke",
        ("selector", selector),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_right_click</c>.</summary>
internal sealed class UiRightClick(
    string selector,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_right_click",
        ("selector", selector),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_send_keys</c>.</summary>
internal sealed class UiSendKeys(
    string text,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_send_keys",
        ("text", text),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_set_value</c>.</summary>
internal sealed class UiSetValue(
    string selector,
    string text,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_set_value",
        ("selector", selector),
        ("text", text),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_snapshot</c>.</summary>
internal sealed class UiSnapshot(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_snapshot",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_wait_for_element</c>.</summary>
internal sealed class UiWaitForElement(
    string? selector = null,
    string? target = null,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_wait_for_element",
        ("selector", selector),
        ("target", target),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>ui_wait_idle</c>.</summary>
internal sealed class UiWaitIdle(
    string? target = null,
    Number? timeoutMilliseconds = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "ui_wait_idle",
        ("target", target),
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
