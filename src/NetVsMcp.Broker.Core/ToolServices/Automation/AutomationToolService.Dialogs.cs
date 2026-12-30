using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Automation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Automation;

internal sealed partial class AutomationToolService : BrokerToolServiceBase
{

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "dialog_list", Title = "List Visual Studio Dialogs", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Reads visible VS-process modal dialogs while VS is busy or awaiting input. Returns title, message (the dialog's texts without the rows of its lists, at most 2000 characters), dialogId, buttons (buttonId/name/isEnabled) and truncation. Debug tools expose dbgModalBlock; pending IDE tools expose dialog_blocked metadata with dialogs/operationId. Use those IDs with dialog_respond; call dialog_list for independent inspection or refreshed IDs. An open dialog and its buttons keep their IDs across listings. Debuggee dialogs use ui_* on /mcp-wu. Returns dialog array; disabled buttons retain isEnabled=false. Empty means no supported dialog found.")]
    public Task<ToolResponse<IReadOnlyList<DialogInfo>>> DialogList(
        [Description(DialogSessionDescription)] string? sessionId = null,
        [Description(DialogSolutionNameDescription)] string? solutionName = null,
        [Description(DialogSolutionPathDescription)] string? solutionPath = null,
        CancellationToken cancellationToken = default) =>
        DispatchDialog((pid, ct) => _dialogs.ListAsync(pid, ct), sessionId, solutionName, solutionPath, cancellationToken);


    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "dialog_respond", Title = "Respond to Visual Studio Dialog", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = true)]
    [Description("Invokes a Visual Studio modal button within existing authorization. A successful invocation only confirms the click was sent. Check debug_status with the same sessionId and any operationId to recover the original result without replay. Refresh IDs with dialog_list after a timeout or rejection.")]
    public Task<ToolResponse<bool>> DialogRespond(
        [Description("Exact opaque dialogId returned in a dialog object by the latest dialog_list, dialog_blocked metadata.dialogs, or debug_status for this VS process. Not a window title or handle. A dialog keeps its ID while it stays open; a response attempt consumes it.")] string dialogId,
        [Description("Exact returned button ID from that dialog. Choose the intended button by name. isEnabled: false marks disabled buttons.")] string buttonId,
        [Description(DialogSessionDescription)] string? sessionId = null,
        [Description(DialogSolutionNameDescription)] string? solutionName = null,
        [Description(DialogSolutionPathDescription)] string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(dialogId) || string.IsNullOrWhiteSpace(buttonId))
            return Task.FromResult(FailWithCode<bool>("dialogId and buttonId from dialog_list are required.", ToolErrorCodes.InvalidRequest));
        return DispatchDialog((pid, ct) => _dialogs.RespondAsync(pid, dialogId, buttonId, ct), sessionId, solutionName, solutionPath, cancellationToken);
    }


    private async Task<ToolResponse<T>> DispatchDialog<T>(Func<int, CancellationToken, Task<T>> operation,
        string? sessionId, string? solutionName, string? solutionPath, CancellationToken cancellationToken,
        [CallerMemberName] string toolName = "")
    {
        var target = CreateTarget(sessionId, solutionName, solutionPath);
        var route = _runtime.Sessions.Resolve(target);
        var watch = Stopwatch.StartNew();
        ToolResponse<T> response;
        if (!route.Success)
            response = new ToolResponse<T>(false, default, route.Message, CreateRouteFailureMetadata(route));
        else
        {
            try
            {
                using var lease = _runtime.Sessions.BeginDispatch(route.Session!.SessionId);
                response = ToolResponse<T>.Ok(await operation(route.Session.ProcessId, cancellationToken));
            }
            catch (TimeoutException)
            {
                response = FailWithCode<T>("Dialog automation timed out. Call dialog_list before attempting another response; a button invocation may already have occurred.", ToolErrorCodes.OperationTimedOut);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { throw; }
            catch (KeyNotFoundException ex)
            {
                response = FailWithCode<T>(ex.Message, ToolErrorCodes.InvalidRequest);
            }
            catch (Exception ex)
            {
                response = FailWithCode<T>($"Dialog automation failed: {ex.Message}", ToolErrorCodes.VisualStudioError);
            }
        }
        AuditToolResult(toolName, target, response.Success, route.Session?.SessionId, response.Message,
            responsePayload: response, duration: watch.Elapsed);
        return response;
    }

}
