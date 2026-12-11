using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Contracts.Interfaces;

/// <summary>Session state retained by the extension across router changes.</summary>
public interface IRouterSessionRpc : IVisualStudioSessionRpc
{
    Task<SessionAutomationControl> SessionAutomationControlAsync(bool? paused, CancellationToken cancellationToken);
}
