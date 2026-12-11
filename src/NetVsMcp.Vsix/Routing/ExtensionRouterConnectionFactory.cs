using System;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;

namespace NetVsMcp.Vsix.Routing;

internal sealed class ExtensionRouterConnectionFactory(string pipeName, object localTarget) : IBrokerConnectionFactory
{
    public async Task<IBrokerConnection> ConnectAsync(CancellationToken token)
    {
        var stream = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        try
        {
            await stream.ConnectAsync(2000, token).ConfigureAwait(false);
            return new JsonRpcBrokerConnection(stream, localTarget);
        }
        catch (Exception ex) when (ex is IOException or TimeoutException)
        {
            stream.Dispose();
            throw new BrokerConnectionException(BrokerConnectivityIssue.NotRunning,
                "The extension router is starting or reconnecting.", ex);
        }
        catch { stream.Dispose(); throw; }
    }
}
