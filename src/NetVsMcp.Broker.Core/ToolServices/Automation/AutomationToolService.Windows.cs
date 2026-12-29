using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Ide;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Automation;

internal sealed partial class AutomationToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "window_list", Title = "List Visual Studio Windows", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns an array of Visual Studio windows with captions and categories. isActive appears when true; isVisible appears when false. Request includeObjectKind for Visual Studio window type IDs.")]
    public Task<ToolResponse<IReadOnlyList<WindowListEntry>>> WindowList(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        bool includeObjectKind = false)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) => _inspectionResponseFormatter.FormatWindows(
                await connection.WindowListAsync(ct), includeObjectKind),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "window_activate", Title = "Window Activate", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Activates a Visual Studio window in a routed session. Returns its caption, kind and objectKind.")]
    public Task<ToolResponse<WindowActivateResult>> WindowActivate(
        string? caption = null,
        string? objectKind = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(caption) && string.IsNullOrWhiteSpace(objectKind))
        {
            return Task.FromResult(ToolResponse<WindowActivateResult>.Fail("Window caption or object kind is required."));
        }

        var request = new WindowActivateRequest
        {
            Caption = NormalizeOptional(caption),
            ObjectKind = NormalizeOptional(objectKind)
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.WindowActivateAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "toolwindow_show", Title = "Toolwindow Show", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Shows a Visual Studio tool window in a routed session and returns its caption, kind and objectKind. Pass caption or objectKind; there is no toolWindow argument.")]
    public Task<ToolResponse<ToolWindowResult>> ToolwindowShow(
        [Description("Visible tool window caption, for example Error List. Required when objectKind is omitted.")]
        string? caption = null,
        [Description("Visual Studio tool window object kind GUID. Required when caption is omitted.")]
        string? objectKind = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (CreateToolWindowRequest(caption, objectKind) is not { } request)
        {
            return Task.FromResult(ToolResponse<ToolWindowResult>.Fail("Tool window caption or object kind is required."));
        }

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.ToolWindowShowAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "toolwindow_hide", Title = "Toolwindow Hide", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Hides a Visual Studio tool window in a routed session and returns its caption, kind and objectKind. Pass caption or objectKind; there is no toolWindow argument.")]
    public Task<ToolResponse<ToolWindowResult>> ToolwindowHide(
        [Description("Visible tool window caption, for example Error List. Required when objectKind is omitted.")]
        string? caption = null,
        [Description("Visual Studio tool window object kind GUID. Required when caption is omitted.")]
        string? objectKind = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (CreateToolWindowRequest(caption, objectKind) is not { } request)
        {
            return Task.FromResult(ToolResponse<ToolWindowResult>.Fail("Tool window caption or object kind is required."));
        }

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.ToolWindowHideAsync(request, ct),
            cancellationToken);
    }


    private static ToolWindowRequest? CreateToolWindowRequest(string? caption, string? objectKind)
    {
        if (string.IsNullOrWhiteSpace(caption) && string.IsNullOrWhiteSpace(objectKind))
        {
            return null;
        }

        return new ToolWindowRequest
        {
            Caption = NormalizeOptional(caption),
            ObjectKind = NormalizeOptional(objectKind)
        };
    }

}
