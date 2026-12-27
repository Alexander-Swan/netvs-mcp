namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>web_blazor_get_components</c>.</summary>
internal sealed class WebBlazorGetComponents(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_blazor_get_components",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_blazor_get_state</c>.</summary>
internal sealed class WebBlazorGetState(
    string? selector = null,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_blazor_get_state",
        ("selector", selector),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_blazor_inspect</c>.</summary>
internal sealed class WebBlazorInspect(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_blazor_inspect",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_blazor_inspect_circuit</c>.</summary>
internal sealed class WebBlazorInspectCircuit(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_blazor_inspect_circuit",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_blazor_inspect_wasm</c>.</summary>
internal sealed class WebBlazorInspectWasm(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_blazor_inspect_wasm",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_blazor_trigger_event</c>.</summary>
internal sealed class WebBlazorTriggerEvent(
    string selector,
    string eventName,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_blazor_trigger_event",
        ("selector", selector),
        ("eventName", eventName),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_blazor_wait_ready</c>.</summary>
internal sealed class WebBlazorWaitReady(
    Number? timeoutMilliseconds = null,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_blazor_wait_ready",
        ("timeoutMilliseconds", timeoutMilliseconds),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_connect</c>.</summary>
internal sealed class WebConnect(
    string? url = null,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_connect",
        ("url", url),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_console</c>.</summary>
internal sealed class WebConsole(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_console",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_disconnect</c>.</summary>
internal sealed class WebDisconnect(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_disconnect",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_dom_get</c>.</summary>
internal sealed class WebDomGet(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_dom_get",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_dom_query</c>.</summary>
internal sealed class WebDomQuery(
    string selector,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_dom_query",
        ("selector", selector),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_element_click</c>.</summary>
internal sealed class WebElementClick(
    string selector,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_element_click",
        ("selector", selector),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_element_set_value</c>.</summary>
internal sealed class WebElementSetValue(
    string selector,
    string text,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_element_set_value",
        ("selector", selector),
        ("text", text),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_js_execute</c>.</summary>
internal sealed class WebJsExecute(
    string? text = null,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_js_execute",
        ("text", text),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_navigate</c>.</summary>
internal sealed class WebNavigate(
    string? url = null,
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_navigate",
        ("url", url),
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_network</c>.</summary>
internal sealed class WebNetwork(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_network",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_screenshot</c>.</summary>
internal sealed class WebScreenshot(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_screenshot",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>web_status</c>.</summary>
internal sealed class WebStatus(
    string? target = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "web_status",
        ("target", target),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
