using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Automation;

internal sealed partial class AutomationToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "session_automation_control", Title = "Pause Session Mutations", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Inspects or pauses new automation mutations for an explicit session. Omit paused to inspect; true blocks new mutations but preserves reads and build_cancel/debug_break recovery. Existing commands continue as activeMethod; neither developer nor debuggee is suspended. false resumes automation. Current extensions retain state for the VS session, including router takeover; legacy state lasts for the router lifetime. Setting returns true; querying returns paused.")]
    public ToolResponse<SessionAutomationControl> SessionAutomationControl(string sessionId, bool? paused = null)
    {
        if (string.IsNullOrWhiteSpace(sessionId)) return ToolResponse<SessionAutomationControl>.Fail("An explicit sessionId is required.");
        var route = _runtime.Sessions.Resolve(CreateTarget(sessionId, null, null));
        if (!route.Success || route.Session is null)
            return new(false, null, route.Message, CreateRouteFailureMetadata(route));
        if (_runtime.Connections.TryGet(route.Session.SessionId, out var connection) && connection is IRouterSessionRpc retained)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(5));
            try
            {
                var result = retained.SessionAutomationControlAsync(paused, timeout.Token).WaitAsync(timeout.Token).GetAwaiter().GetResult();
                return ToolResponse<SessionAutomationControl>.Ok(result);
            }
            catch (StreamJsonRpc.RemoteMethodNotFoundException) { /* Legacy extension compatibility. */ }
            catch (Exception ex) { return ToolResponse<SessionAutomationControl>.Fail(ex.Message); }
        }
        var state = _runtime.Mutations.Inspect(route.Session.SessionId, paused);
        return ToolResponse<SessionAutomationControl>.Ok(new(route.Session.SessionId, state.Paused, state.Active));
    }

}
