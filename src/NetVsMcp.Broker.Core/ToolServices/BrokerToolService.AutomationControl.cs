using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Interfaces;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Services;

internal sealed partial class BrokerToolService
{
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "session_automation_control", Title = "Pause Session Mutations", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Inspects or pauses new automation mutations for an explicitly selected session. Omit paused to inspect; paused=true blocks new commands while preserving reads and build-cancel/debug-break recovery controls. Already-running commands continue and are reported as activeMethod. Pausing does not suspend the developer or debuggee. Resume with paused=false; current extensions retain state for the VS session lifetime, including router takeover. Legacy extensions retain state for the router lifetime. Compact output. Setting paused returns true; querying returns paused. Controls automation, not debuggee execution.")]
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
