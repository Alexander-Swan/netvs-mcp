using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;
using NetVsMcp.Broker.Services;
using Xunit;

namespace NetVsMcp.Hosting.Tests;

public sealed class LoopbackListenerTests
{
    // EmbedIO drops its entry for 127.0.0.1 with the last listener there, and lost one that started at that moment.
    [Fact]
    public async Task ListenersStartWhileOthersStop()
    {
        await Task.WhenAll(FreePorts(4).Select(port => Task.Run(() =>
        {
            for (var i = 0; i < 1000; i++)
            {
                var listener = LoopbackListener.Start(port);
                LoopbackListener.Stop(listener);
                LoopbackListener.Dispose(listener);
            }
        })));
    }

    private static int[] FreePorts(int count)
    {
        var probes = Enumerable.Range(0, count).Select(_ => new TcpListener(IPAddress.Loopback, 0)).ToArray();
        foreach (var probe in probes) probe.Start();
        var ports = probes.Select(probe => ((IPEndPoint)probe.LocalEndpoint).Port).ToArray();
        foreach (var probe in probes) probe.Stop();
        return ports;
    }
}
