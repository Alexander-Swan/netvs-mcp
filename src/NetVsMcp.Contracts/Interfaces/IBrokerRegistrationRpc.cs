using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Contracts.Interfaces;

public interface IBrokerRegistrationRpc
{
    Task<ToolResponse> PublishEventsAsync(VsEventBatch batch, CancellationToken cancellationToken);

    Task<ToolResponse> RegisterAsync(VsSessionRegistration registration, CancellationToken cancellationToken);

    Task<ToolResponse> UpdateAsync(VsSessionUpdate update, CancellationToken cancellationToken);

    Task<ToolResponse> HeartbeatAsync(string sessionId, CancellationToken cancellationToken);

    Task<ToolResponse> UnregisterAsync(string sessionId, CancellationToken cancellationToken);

    Task<ToolResponse> ShutdownAsync(CancellationToken cancellationToken);
}
