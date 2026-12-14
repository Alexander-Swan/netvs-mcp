using System;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Vsix.Sessions;

namespace NetVsMcp.Vsix.Interfaces;

internal interface ISessionEventConnection
{
    Task PublishEventsAsync(VsEventBatch batch, CancellationToken cancellationToken);
}

internal interface IDisconnectAwareBrokerConnection
{
    Task Completion { get; }
}

internal interface IBrokerConnection : IDisposable
{
    bool IsConnected { get; }
    Task RegisterAsync(VsRegistrationRequest request, CancellationToken cancellationToken);
    Task HeartbeatAsync(VsHeartbeatRequest request, CancellationToken cancellationToken);
    Task UnregisterAsync(string sessionId, CancellationToken cancellationToken);
    Task ShutdownAsync(CancellationToken cancellationToken);
}
