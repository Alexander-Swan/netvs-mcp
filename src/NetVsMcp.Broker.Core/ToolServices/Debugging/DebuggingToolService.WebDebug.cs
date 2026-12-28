using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Automation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Debugging;

internal sealed partial class DebuggingToolService : BrokerToolServiceBase
{
    private const string BrowserToolingDescription = "Use web_* only without dedicated browser tooling (e.g. Playwright/Chrome DevTools), or for browser/debuggee work routed through VS. ";
    private const string WebAutomationDescription = BrowserToolingDescription + "Uses the browser connected by web_connect, or a lower-fidelity fallback without one. ";
    private const string CdpAutomationDescription = BrowserToolingDescription + "Needs web_connect to a CDP endpoint first. ";


    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_connect", Title = "Web Connect", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(BrowserToolingDescription + "Connects browser debugging with an available VSIX browser backend. Pass a Chrome or Edge remote debugging endpoint as target, such as http://127.0.0.1:9222, for CDP-backed JavaScript, console, and network coverage; passing only a page URL may fall back to the Visual Studio browser shell/UIA backend. With a CDP target, url selects an open tab containing it and does not navigate; use web_navigate to open a page.")]
    public Task<ToolResponse<AutomationResult>> WebConnect(string? url = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_connect", target, null, url, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebConnectAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_disconnect", Title = "Web Disconnect", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(BrowserToolingDescription + "Disconnects browser debugging with an available VSIX browser backend.")]
    public Task<ToolResponse<AutomationResult>> WebDisconnect(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_disconnect", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebDisconnectAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_status", Title = "Web Status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(BrowserToolingDescription + "Returns browser debugging status with an available VSIX browser backend. Check the reported backend before choosing follow-up tools: CDP supports JavaScript execution, console, and network inspection; browser-shell/UIA backends provide limited navigation, screenshot, DOM fallback, and UI automation.")]
    public Task<ToolResponse<AutomationResult>> WebStatus(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_status", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebStatusAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_navigate", Title = "Web Navigate", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    [Description(WebAutomationDescription + "Navigates a connected browser with an available VSIX browser backend.")]
    public Task<ToolResponse<AutomationResult>> WebNavigate(string? url = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(url))
        {
            return Task.FromResult(FailWithCode<AutomationResult>("Url is required.", ToolErrorCodes.InvalidRequest));
        }

        return DispatchAutomation("web_navigate", target, null, url, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebNavigateAsync(request, ct), cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_screenshot", Title = "Web Screenshot", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(WebAutomationDescription + "Captures a browser screenshot with an available VSIX browser backend.")]
    public Task<ToolResponse<AutomationResult>> WebScreenshot(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_screenshot", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebScreenshotAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_dom_get", Title = "Web Dom Get", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(WebAutomationDescription + "Returns browser DOM data with an available VSIX browser backend.")]
    public Task<ToolResponse<AutomationResult>> WebDomGet(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_dom_get", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebDomGetAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_dom_query", Title = "Web Dom Query", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(WebAutomationDescription + "Queries browser DOM elements with an available VSIX browser backend.")]
    public Task<ToolResponse<AutomationResult>> WebDomQuery(string selector, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_dom_query", target, selector, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebDomQueryAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_console", Title = "Web Console", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Returns browser console entries with an available VSIX browser backend. Without CDP, shell/UIA may return empty supported results without console entries.")]
    public Task<ToolResponse<AutomationResult>> WebConsole(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_console", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebConsoleAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_js_execute", Title = "Web Js Execute", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Executes JavaScript in a connected browser with an available VSIX browser backend.")]
    public Task<ToolResponse<AutomationResult>> WebJsExecute(string? text = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Task.FromResult(FailWithCode<AutomationResult>("Text is required.", ToolErrorCodes.InvalidRequest));
        }

        return DispatchAutomation("web_js_execute", target, null, null, text, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebJsExecuteAsync(request, ct), cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_blazor_inspect", Title = "Web Blazor Inspect", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Inspects the connected browser page for Blazor runtime markers and reports whether the page appears to be Blazor Server, Blazor WebAssembly, or an unknown Blazor hosting model.")]
    public Task<ToolResponse<AutomationResult>> WebBlazorInspect(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_blazor_inspect", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebBlazorInspectAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_blazor_wait_ready", Title = "Web Blazor Wait Ready", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Waits until the connected browser page exposes observable Blazor readiness markers, such as the Blazor browser global, component markers, or framework resources.")]
    public Task<ToolResponse<AutomationResult>> WebBlazorWaitReady(int timeoutMilliseconds = 10000, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_blazor_wait_ready", target, null, null, null, null, null, null, null, timeoutMilliseconds, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebBlazorWaitReadyAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_blazor_get_components", Title = "Web Blazor Get Components", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Returns observable Blazor component markers from the connected page, including Blazor comment descriptors and elements with Blazor-generated marker attributes. This reports browser-visible markers, not private .NET component instances.")]
    public Task<ToolResponse<AutomationResult>> WebBlazorGetComponents(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_blazor_get_components", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebBlazorGetComponentsAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_blazor_get_state", Title = "Web Blazor Get State", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Returns browser-visible Blazor page state for a selector or the document, including form values, status text, component markers, and runtime/resource markers. This does not expose private .NET component fields.")]
    public Task<ToolResponse<AutomationResult>> WebBlazorGetState(string? selector = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_blazor_get_state", target, selector, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebBlazorGetStateAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_blazor_trigger_event", Title = "Web Blazor Trigger Event", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Dispatches a browser event such as click, input, change, keydown, or submit on a selected element in a connected Blazor page.")]
    public Task<ToolResponse<AutomationResult>> WebBlazorTriggerEvent(string selector, string eventName, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (ValidateSelector(selector) is { } selectorValidation)
        {
            return Task.FromResult(FailWithCode<AutomationResult>(selectorValidation, ToolErrorCodes.InvalidRequest));
        }

        if (string.IsNullOrWhiteSpace(eventName))
        {
            return Task.FromResult(FailWithCode<AutomationResult>("Event name is required.", ToolErrorCodes.InvalidRequest));
        }

        return DispatchAutomation("web_blazor_trigger_event", target, selector, null, eventName, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebBlazorTriggerEventAsync(request, ct), cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_blazor_inspect_circuit", Title = "Web Blazor Inspect Circuit", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Inspects observable Blazor Server circuit indicators on the connected page, including _blazor resources, server component descriptors, and SignalR endpoint evidence.")]
    public Task<ToolResponse<AutomationResult>> WebBlazorInspectCircuit(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_blazor_inspect_circuit", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebBlazorInspectCircuitAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_blazor_inspect_wasm", Title = "Web Blazor Inspect Wasm", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Inspects observable Blazor WebAssembly runtime resources on the connected page, including dotnet JavaScript, .wasm, boot JSON, and loaded framework resources.")]
    public Task<ToolResponse<AutomationResult>> WebBlazorInspectWasm(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_blazor_inspect_wasm", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebBlazorInspectWasmAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_network", Title = "Web Network", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = true)]
    [Description(CdpAutomationDescription + "Returns browser network events with an available VSIX browser backend. Without CDP, shell/UIA may return empty supported results without network events.")]
    public Task<ToolResponse<AutomationResult>> WebNetwork(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_network", target, null, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebNetworkAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_element_click", Title = "Web Element Click", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    [Description(WebAutomationDescription + "Clicks a browser element with an available VSIX browser backend. Shell/UIA selector is UIA or visible/accessibility text, not CSS. Use DOM tools/CDP for CSS/JavaScript targeting.")]
    public Task<ToolResponse<AutomationResult>> WebElementClick(string selector, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_element_click", target, selector, null, null, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebElementClickAsync(request, ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "web_element_set_value", Title = "Web Element Set Value", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = true)]
    [Description(WebAutomationDescription + "Sets a browser element value with an available VSIX browser backend. Shell/UIA selector is UIA or visible/accessibility text, not CSS. Use DOM tools/CDP for CSS/JavaScript targeting.")]
    public Task<ToolResponse<AutomationResult>> WebElementSetValue(string selector, string text, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchAutomation("web_element_set_value", target, selector, null, text, null, null, null, null, 5000, sessionId, solutionName, solutionPath, static (connection, request, ct) => connection.WebElementSetValueAsync(request, ct), cancellationToken);

}
