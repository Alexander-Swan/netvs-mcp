using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Contracts;
using NetVsMcp.Vsix.Interfaces;
using StreamJsonRpc;
using NetVsMcp.Vsix.Sessions;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Vsix.Routing;

internal sealed class JsonRpcBrokerConnection : IBrokerConnection, ISessionEventConnection, IDisconnectAwareBrokerConnection
{
    private static readonly TimeSpan RpcTimeout = TimeSpan.FromSeconds(15);

    private readonly NamedPipeClientStream stream;
    private readonly JsonRpc rpc;
    private bool disposed;

    public JsonRpcBrokerConnection(NamedPipeClientStream stream, object localRpcTarget)
    {
        this.stream = stream;
        rpc = JsonRpc.Attach(stream, localRpcTarget);
    }

    public bool IsConnected => !disposed && stream.IsConnected && !rpc.Completion.IsCompleted;

    public Task Completion => rpc.Completion;

    public Task PublishEventsAsync(VsEventBatch batch, CancellationToken cancellationToken) =>
        InvokeAndValidateAsync("PublishEventsAsync", cancellationToken, batch);

    public Task RegisterAsync(VsRegistrationRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return InvokeAndValidateAsync(
            "RegisterAsync",
            cancellationToken,
            VsContractMapping.ToRegistration(request));
    }

    public Task HeartbeatAsync(VsHeartbeatRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return HeartbeatAndUpdateAsync(request, cancellationToken);
    }

    public Task UnregisterAsync(string sessionId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return InvokeAndValidateAsync("UnregisterAsync", cancellationToken, sessionId);
    }

    public Task ShutdownAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return InvokeAndValidateAsync("ShutdownAsync", cancellationToken);
    }

    private async Task HeartbeatAndUpdateAsync(VsHeartbeatRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await InvokeAndValidateAsync(
            "UpdateAsync",
            cancellationToken,
            VsContractMapping.ToUpdate(request));
        cancellationToken.ThrowIfCancellationRequested();
        await InvokeAndValidateAsync("HeartbeatAsync", cancellationToken, request.Session.SessionId);
    }

    private async Task InvokeAndValidateAsync(
        string targetName,
        CancellationToken cancellationToken,
        params object?[] arguments)
    {
        var response = await WithTimeoutAsync(
            rpc.InvokeAsync<ToolResponse>(targetName, arguments),
            targetName,
            cancellationToken);

        if (!response.Success)
        {
            throw CreateBrokerRpcException(targetName, response);
        }
    }

    private static Exception CreateBrokerRpcException(string targetName, ToolResponse response)
    {
        if (response.Metadata?.TryGetValue("error_code", out var errorCode) == true &&
            string.Equals(errorCode, ToolErrorCodes.ProtocolMismatch, StringComparison.Ordinal))
        {
            return new BrokerConnectionException(
                BrokerConnectivityIssue.UpdateRequired,
                response.Message ?? $"Broker RPC '{targetName}' failed due to an incompatible broker version.",
                metadata: response.Metadata);
        }

        return new InvalidOperationException(response.Message ?? $"Broker RPC '{targetName}' failed.");
    }

    private static async Task<T> WithTimeoutAsync<T>(
        Task<T> operation,
        string targetName,
        CancellationToken cancellationToken)
    {
#pragma warning disable VSTHRD003 // RPC tasks are started by StreamJsonRpc; this helper bounds how long the lifecycle waits on them.
        var timeout = Task.Delay(RpcTimeout, cancellationToken);
        var completed = await Task.WhenAny(operation, timeout).ConfigureAwait(false);

        if (completed == operation)
        {
            return await operation.ConfigureAwait(false);
        }
#pragma warning restore VSTHRD003

        cancellationToken.ThrowIfCancellationRequested();
        throw new TimeoutException($"Broker RPC '{targetName}' timed out after {RpcTimeout.TotalSeconds:0} seconds.");
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        rpc.Dispose();
        stream.Dispose();
    }
}
