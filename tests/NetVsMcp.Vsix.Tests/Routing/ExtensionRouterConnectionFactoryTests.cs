using System;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Routing;

namespace NetVsMcp.Vsix.Tests.Routing;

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

    [Fact]
    public async Task ClosedRouterPipeWakesHeartbeatWaitAndPreservesNextStateChange()
    {
        var pipe = "netvs-mcp-router-test-" + Guid.NewGuid().ToString("N");
        using var server = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        var accepted = server.WaitForConnectionAsync();
        using var connection = await new ExtensionRouterConnectionFactory(pipe, new object()).ConnectAsync(CancellationToken.None);
        await accepted;
        using var changed = new SemaphoreSlim(0, 1);
        var waiting = RouterConnectionWait.WaitAsync(connection, changed, TimeSpan.FromSeconds(10), CancellationToken.None);

        server.Dispose();

        Assert.Same(waiting, await Task.WhenAny(waiting, Task.Delay(TimeSpan.FromSeconds(2))));
        await waiting;
        Assert.False(connection.IsConnected);
        changed.Release();
        Assert.True(await changed.WaitAsync(TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public async Task HeartbeatWaitStillHonorsCancellationOnAnOpenPipe()
    {
        var pipe = "netvs-mcp-router-test-" + Guid.NewGuid().ToString("N");
        using var server = new NamedPipeServerStream(pipe, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
        var accepted = server.WaitForConnectionAsync();
        using var connection = await new ExtensionRouterConnectionFactory(pipe, new object()).ConnectAsync(CancellationToken.None);
        await accepted;
        using var changed = new SemaphoreSlim(0, 1);
        using var cancellation = new CancellationTokenSource();
        var waiting = RouterConnectionWait.WaitAsync(connection, changed, TimeSpan.FromSeconds(10), cancellation.Token);

        cancellation.Cancel();

#pragma warning disable VSTHRD003 // The assertion observes a locally started pipe wait, independent of the VS UI thread.
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting);
#pragma warning restore VSTHRD003
        changed.Release();
        Assert.True(await changed.WaitAsync(TimeSpan.FromSeconds(1)));
        Assert.True(connection.IsConnected);
    }
}
