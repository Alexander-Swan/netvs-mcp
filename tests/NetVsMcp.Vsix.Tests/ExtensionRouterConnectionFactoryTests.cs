using System;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;

namespace NetVsMcp.Vsix.Tests;

public sealed class ExtensionRouterConnectionFactoryTests
{
    [Fact]
    public async Task RouterConnectionRecoversWhenAnElectedListenerAppears()
    {
        var pipe = "netvs-mcp-router-test-" + Guid.NewGuid().ToString("N");
        var factory = new ExtensionRouterConnectionFactory(pipe, new object());
        var failure = await Assert.ThrowsAsync<BrokerConnectionException>(() => factory.ConnectAsync(CancellationToken.None));
        Assert.Equal(BrokerConnectivityIssue.NotRunning, failure.Issue);
        using var server = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        var accepted = server.WaitForConnectionAsync();
        using var connection = await factory.ConnectAsync(CancellationToken.None);
        await accepted;
        Assert.True(server.IsConnected);
    }
}
