using System;
using System.Threading;
using System.Threading.Tasks;

namespace NetVsMcp.Vsix.Routing;

internal static class RouterConnectionWait
{
    public static async Task WaitAsync(IBrokerConnection connection, SemaphoreSlim stateChanged,
        TimeSpan interval, CancellationToken cancellationToken)
    {
        using var wait = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var changed = stateChanged.WaitAsync(interval, wait.Token);
        try
        {
            if (connection is IDisconnectAwareBrokerConnection transport)
            {
                // A router handoff closes the pipe. Reconnect immediately instead of waiting
                // for the next heartbeat while the new router has an empty session list.
#pragma warning disable VSTHRD003 // StreamJsonRpc completes this transport signal independently of the VS UI thread.
                var completed = await Task.WhenAny(changed, transport.Completion).ConfigureAwait(false);
#pragma warning restore VSTHRD003
                if (completed != changed)
                {
                    _ = transport.Completion.Exception;
                    cancellationToken.ThrowIfCancellationRequested();
                    return;
                }
            }

            await changed.ConfigureAwait(false);
        }
        finally
        {
            // Do not leave a pending semaphore waiter that could consume a later state change.
            await wait.CancelAsync().ConfigureAwait(false);
            try { await changed.ConfigureAwait(false); }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { }
        }
    }
}
