using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Sessions;
using NetVsMcp.Contracts.Sessions;

namespace NetVsMcp.Vsix.Routing;

internal sealed class BrokerRegistrationLifecycle : IDisposable
{
    private static readonly TimeSpan HeartbeatInterval = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan InitialReconnectDelay = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan MaxReconnectDelay = TimeSpan.FromSeconds(30);

    private readonly IVisualStudioSessionSnapshotProvider snapshotProvider;
    private readonly IVisualStudioCapabilityCatalog capabilities;
    private readonly IVisualStudioStateChangeMonitor stateMonitor;
    private readonly IBrokerConnectionFactory connectionFactory;
    private readonly IBrokerNotificationService notificationService;
    private readonly NetVsMcp.Contracts.Sessions.SessionEventBuffer? events;
    private readonly CancellationTokenSource stop = new();
    private readonly SemaphoreSlim stateChanged = new(0, 1);

    private IBrokerConnection? activeConnection;
    private volatile bool disposed;

    public BrokerRegistrationLifecycle(
        IVisualStudioSessionSnapshotProvider snapshotProvider,
        IVisualStudioCapabilityCatalog capabilities,
        IVisualStudioStateChangeMonitor stateMonitor,
        IBrokerConnectionFactory connectionFactory,
        IBrokerNotificationService notificationService,
        NetVsMcp.Contracts.Sessions.SessionEventBuffer? events = null)
    {
        this.snapshotProvider = snapshotProvider;
        this.capabilities = capabilities;
        this.stateMonitor = stateMonitor;
        this.connectionFactory = connectionFactory;
        this.notificationService = notificationService;
        this.events = events;
        this.stateMonitor.StateChanged += OnVisualStudioStateChanged;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _ = Task.Run(() => RunConnectionLoopAsync(stop.Token), stop.Token);
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        if (disposed)
        {
            return;
        }

        disposed = true;
        stateMonitor.StateChanged -= OnVisualStudioStateChanged;
        stop.Cancel();
        notificationService.Clear();

        // Give unregistration two seconds while allowing VS UI work to continue.
        // The connection loop may also be disconnecting; it takes ownership atomically below.
        ThreadHelper.JoinableTaskFactory.Run(async () =>
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try
            {
                await UnregisterAndDisconnectAsync(timeout.Token, requestBrokerShutdown: true);
            }
            catch (Exception ex)
            {
                Trace.TraceInformation("NetVsMcp broker disconnect-on-dispose skipped: {0}", ex.Message);
            }
        });

        stateChanged.Dispose();
        stop.Dispose();

        if (notificationService is IDisposable disposableNotificationService)
        {
            disposableNotificationService.Dispose();
        }
    }

    private async Task RunConnectionLoopAsync(CancellationToken cancellationToken)
    {
        var reconnectDelay = InitialReconnectDelay;

        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                activeConnection = await connectionFactory.ConnectAsync(cancellationToken);
                await RegisterAsync(activeConnection, cancellationToken);
                notificationService.Clear();
                reconnectDelay = InitialReconnectDelay;
                await RunConnectedSessionAsync(activeConnection, cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                return;
            }
            catch (BrokerConnectionException ex)
            {
                notificationService.Show(ex.Issue);
                Trace.TraceWarning("NetVsMcp broker connection issue ({0}): {1}", ex.Issue, ex.Message);
            }
            catch (Exception ex)
            {
                Trace.TraceWarning("NetVsMcp broker connection failed: {0}", ex);
            }
            finally
            {
                await UnregisterAndDisconnectAsync(CancellationToken.None, requestBrokerShutdown: disposed);
            }

            await DelayBeforeReconnectAsync(reconnectDelay, cancellationToken);
            reconnectDelay = TimeSpan.FromMilliseconds(
                Math.Min(reconnectDelay.TotalMilliseconds * 2, MaxReconnectDelay.TotalMilliseconds));
        }
    }

    private async Task RegisterAsync(IBrokerConnection connection, CancellationToken cancellationToken)
    {
        var snapshot = await snapshotProvider.CaptureAsync(cancellationToken);
        var registration = VsRegistrationRequest.FromSnapshot(snapshot, capabilities);
        await connection.RegisterAsync(registration, cancellationToken);
    }

    private async Task RunConnectedSessionAsync(IBrokerConnection connection, CancellationToken cancellationToken)
    {
        using var connected = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var publishing = PublishEventsAsync(connection, connected.Token);
        try
        {
            await RunConnectedHeartbeatLoopAsync(connection, cancellationToken);
        }
        finally
        {
            await connected.CancelAsync();
            try { await publishing; }
            catch (OperationCanceledException) { }
        }
    }

    private async Task PublishEventsAsync(IBrokerConnection connection, CancellationToken ct)
    {
        if (events is null || connection is not ISessionEventConnection publisher) return;
        try
        {
            var batch = events.Snapshot();
            while (!ct.IsCancellationRequested && connection.IsConnected)
            {
                await publisher.PublishEventsAsync(batch, ct);
                await events.WaitAsync(batch.Epoch, batch.Watermark, TimeSpan.FromSeconds(20), ct);
                batch = events.Snapshot();
            }
        }
        catch (StreamJsonRpc.RemoteMethodNotFoundException)
        { Trace.TraceInformation("Broker does not support session events; retaining legacy heartbeat behavior."); }
        catch (OperationCanceledException) when (ct.IsCancellationRequested) { }
        catch (Exception ex)
        {
            Trace.TraceWarning("Session event publication interrupted; reconnecting for reconciliation: {0}", ex.Message);
            connection.Dispose();
        }
    }

    private async Task RunConnectedHeartbeatLoopAsync(IBrokerConnection connection, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested && connection.IsConnected)
        {
            await SendHeartbeatAsync(connection, cancellationToken);
            await RouterConnectionWait.WaitAsync(connection, stateChanged, HeartbeatInterval, cancellationToken);
        }
    }

    private async Task SendHeartbeatAsync(IBrokerConnection connection, CancellationToken cancellationToken)
    {
        var snapshot = await snapshotProvider.CaptureAsync(cancellationToken);
        await connection.HeartbeatAsync(VsHeartbeatRequest.FromSnapshot(snapshot, capabilities), cancellationToken);
    }

    private async Task UnregisterAndDisconnectAsync(CancellationToken cancellationToken, bool requestBrokerShutdown)
    {
        // Only one of Dispose and the reconnect loop may unregister and dispose this connection.
        var connection = Interlocked.Exchange(ref activeConnection, null);

        if (connection is null)
        {
            return;
        }

        try
        {
            if (!connection.IsConnected) return;
            try
            {
                await connection.UnregisterAsync(SessionIdentity.CurrentProcessSessionId(), cancellationToken);
            }
            catch (Exception ex)
            {
                Trace.TraceInformation("NetVsMcp broker unregister skipped: {0}", ex.Message);
            }

            if (requestBrokerShutdown)
            {
                try
                {
                    await connection.ShutdownAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    Trace.TraceInformation("NetVsMcp broker shutdown request skipped: {0}", ex.Message);
                }
            }
        }
        finally
        {
            connection.Dispose();
        }
    }

    private static async Task DelayBeforeReconnectAsync(TimeSpan reconnectDelay, CancellationToken cancellationToken)
    {
        await Task.Delay(reconnectDelay, cancellationToken);
    }

    private void OnVisualStudioStateChanged(object? sender, VisualStudioStateChangedEventArgs e)
    {
        if (disposed)
        {
            return;
        }

        if (stateChanged.CurrentCount == 0)
        {
            stateChanged.Release();
        }
    }
}
