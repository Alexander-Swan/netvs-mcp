using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using NetVsMcp.Contracts;
using StreamJsonRpc;
using NetVsMcp.Contracts.Interfaces;

namespace NetVsMcp.Broker.Services;

internal sealed class VsixRegistrationPipeListener : IAsyncDisposable
{
    private readonly BrokerOptions _options;
    private readonly SessionRegistry _sessions;
    private readonly IVsSessionConnectionMap _connections;
    private readonly BrokerShutdownPolicy _shutdownPolicy;
    private readonly object? _management;
    private readonly List<Task> _clientTasks = [];
    private readonly object _gate = new();
    private CancellationTokenSource? _listenerCancellation;
    private Task? _listenerTask;

    public VsixRegistrationPipeListener(
        BrokerOptions options,
        SessionRegistry sessions,
        IVsSessionConnectionMap connections,
        BrokerShutdownPolicy? shutdownPolicy = null,
        object? management = null)
    {
        _options = options;
        _sessions = sessions;
        _connections = connections;
        _shutdownPolicy = shutdownPolicy ?? new BrokerShutdownPolicy();
        _management = management;
    }

    public bool IsRunning => _listenerTask is { IsCompleted: false };

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (_listenerTask is { IsCompleted: false })
        {
            return Task.CompletedTask;
        }

        cancellationToken.ThrowIfCancellationRequested();
        var firstPipe = CreatePipe(ToServerPipeName(_options.PipeName));
        _listenerCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _listenerTask = Task.Run(() => ListenAsync(firstPipe, _listenerCancellation.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    public async Task StopAsync()
    {
        if (_listenerCancellation is null)
        {
            return;
        }

        await _listenerCancellation.CancelAsync();

        if (_listenerTask is not null)
        {
            await AwaitWithoutCancellation(_listenerTask);
        }

        Task[] clientTasks;
        lock (_gate)
        {
            clientTasks = [.. _clientTasks];
            _clientTasks.Clear();
        }

        await Task.WhenAll(clientTasks.Select(AwaitWithoutCancellation));
        _listenerCancellation.Dispose();
        _listenerCancellation = null;
        _listenerTask = null;
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private async Task ListenAsync(NamedPipeServerStream firstPipe, CancellationToken cancellationToken)
    {
        var pipeName = ToServerPipeName(_options.PipeName);
        NamedPipeServerStream? pending = firstPipe;

        try
        {
            while (pending is not null && !cancellationToken.IsCancellationRequested)
            {
                var connected = true;
                // After a failed wait, .NET Framework stays registered with the token, and canceling it would then throw
                // because the pipe is closed. This source ends before the pipe does.
                using (var waiting = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                try
                {
                    await pending.WaitForConnectionAsync(waiting.Token);
                }
                catch (IOException)
                {
                    // The client connected and left again before the wait began. That must not end the listener.
                    connected = false;
                }

                // The next pipe opens first: serving starts slowly the first time, all instances that wait for the
                // router connect at once, and .NET Framework gives up on a pipe that is busy for 50 ms. Without
                // another pipe, the name would also be gone for a moment when this one closes.
                var pipe = pending;
                pending = cancellationToken.IsCancellationRequested ? null : CreatePipe(pipeName);
                if (connected)
                {
                    TrackClientTask(Task.Run(() => ServeClientAsync(pipe, cancellationToken), CancellationToken.None));
                }
                else
                {
                    pipe.Dispose();
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        finally { pending?.Dispose(); }
    }

    private static NamedPipeServerStream CreatePipe(string pipeName)
    {
#if NET472
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var security = new PipeSecurity();
        security.SetAccessRuleProtection(true, false);
        security.AddAccessRule(new PipeAccessRule(identity.User!, PipeAccessRights.FullControl, System.Security.AccessControl.AccessControlType.Allow));
        security.AddAccessRule(new PipeAccessRule(new System.Security.Principal.SecurityIdentifier(System.Security.Principal.WellKnownSidType.NetworkSid, null),
            PipeAccessRights.FullControl, System.Security.AccessControl.AccessControlType.Deny));
        return new NamedPipeServerStream(pipeName, PipeDirection.InOut, NamedPipeServerStream.MaxAllowedServerInstances,
            PipeTransmissionMode.Byte, PipeOptions.Asynchronous, 0, 0, security);
#else
        return new NamedPipeServerStream(
                pipeName,
                PipeDirection.InOut,
                NamedPipeServerStream.MaxAllowedServerInstances,
                PipeTransmissionMode.Byte,
                PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
#endif
    }

    private async Task ServeClientAsync(Stream pipe, CancellationToken cancellationToken)
    {
        BrokerRegistrationRpcService? registrationService = null;

        try
        {
            using (pipe)
            using (var jsonRpc = new JsonRpc(pipe))
            {
                var sessionConnection = jsonRpc.Attach<IRouterSessionRpc>();
                registrationService = new BrokerRegistrationRpcService(
                    _sessions,
                    _connections,
                    sessionConnection,
                    _shutdownPolicy.IsShutdownAllowed,
                    _shutdownPolicy.RequestShutdown,
                    requireRetainedState: _options.RequireRetainedSessionState);

                jsonRpc.AddLocalRpcTarget(registrationService);
                if (_management is not null) jsonRpc.AddLocalRpcTarget(_management);
                jsonRpc.StartListening();
                await jsonRpc.Completion.WaitAsync(cancellationToken);
            }
        }
        catch (OperationCanceledException)
        {
        }
        catch (Exception ex)
        {
            Trace.WriteLine($"VSIX registration pipe client failed: {ex}");
        }
        finally
        {
            registrationService?.RemoveRegisteredConnections();
        }
    }

    private void TrackClientTask(Task clientTask)
    {
        lock (_gate)
        {
            _clientTasks.Add(clientTask);
        }

        _ = clientTask.ContinueWith(
            completed =>
            {
                lock (_gate)
                {
                    _clientTasks.Remove(completed);
                }
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private static async Task AwaitWithoutCancellation(Task task)
    {
        try
        {
            await task;
        }
        catch (OperationCanceledException)
        {
        }
    }

    private static string ToServerPipeName(string pipeName)
    {
        const string prefix = @"\\.\pipe\";

        return pipeName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
            ? pipeName[prefix.Length..]
            : pipeName;
    }
}
