using NetVsMcp.Contracts;
using System.Diagnostics;
using System.IO;
using StreamJsonRpc;
using NetVsMcp.Contracts.Interfaces;
using NetVsMcp.Contracts.Routing;

namespace NetVsMcp.Broker.Services.Sessions.Interfaces;

public interface IVsSessionDispatcher
{
    Task<VsSessionDispatchResult<T>> DispatchAsync<T>(
        RoutingTarget? target,
        Func<IVisualStudioSessionRpc, CancellationToken, Task<T>> operation,
        CancellationToken cancellationToken,
        TimeSpan? timeout = null);
}
