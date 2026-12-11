using System;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Broker.Services;
using StreamJsonRpc;

namespace NetVsMcp.Vsix.Routing;

internal static class RouterManagementClient
{
    public static async Task<T> CallAsync<T>(Func<IRouterManagementRpc, CancellationToken, Task<T>> call)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        using var stream = new NamedPipeClientStream(".", BrokerPipeName.CurrentUserDefault(), PipeDirection.InOut, PipeOptions.Asynchronous);
        await stream.ConnectAsync(2000, timeout.Token).ConfigureAwait(false);
        using var rpc = new JsonRpc(stream);
        var management = rpc.Attach<IRouterManagementRpc>();
        rpc.StartListening();
        var operation = call(management, timeout.Token);
        var completed = await Task.WhenAny(operation, Task.Delay(Timeout.Infinite, timeout.Token)).ConfigureAwait(false);
        if (completed != operation) throw new TimeoutException("The router did not respond. Refresh after it reconnects.");
        return await operation.ConfigureAwait(false);
    }
}
