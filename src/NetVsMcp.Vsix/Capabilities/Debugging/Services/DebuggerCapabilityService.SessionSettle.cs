using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Threading;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Services;

internal sealed partial class DebuggerCapabilityService
{
    // Visual Studio keeps tearing down the previous debug session (its debuggee and Hot Reload session) after
    // it reports design mode. A session launched before that finishes can stop at its first breakpoint and
    // then reject continue/step/stop until the debuggee is killed, so a new start waits for the teardown.
    internal static readonly TimeSpan SessionSettleAfterEnd = TimeSpan.FromSeconds(2);
    internal static readonly TimeSpan SessionSettleAfterExit = TimeSpan.FromSeconds(1);
    internal static readonly TimeSpan SessionExitWaitLimit = TimeSpan.FromSeconds(10);

    private readonly HashSet<int> sessionProcessIds = new();
    private int[] endedSessionProcessIds = Array.Empty<int>();
    private DateTime? sessionEndedUtc;

    internal int TrackedSessionProcessCount => sessionProcessIds.Count;

    private void TrackSessionProcess()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            if (eventDebugger?.CurrentProcess is { } process) sessionProcessIds.Add(process.ProcessID);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
        }
    }

    private void MarkSessionEnded()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        // Stopping a session that was attached leaves the program running, so there is no exit to wait for.
        endedSessionProcessIds = startedByAttaching ? Array.Empty<int>() : sessionProcessIds.ToArray();
        sessionProcessIds.Clear();
        sessionEndedUtc = DateTime.UtcNow;
    }

    private async Task WaitForPreviousSessionTeardownAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        if (sessionEndedUtc is not { } endedUtc) return;
        var processIds = endedSessionProcessIds;
        await TaskScheduler.Default;

        DateTime? exitedUtc = null;
        var exitWait = System.Diagnostics.Stopwatch.StartNew();
        while (processIds.Any(IsProcessRunning) && exitWait.Elapsed < SessionExitWaitLimit)
        {
            await Task.Delay(100, cancellationToken).ConfigureAwait(false);
            exitedUtc = DateTime.UtcNow;
        }

        var delay = SessionSettleDelay(endedUtc, exitedUtc, DateTime.UtcNow);
        if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
    }

    internal static TimeSpan SessionSettleDelay(DateTime endedUtc, DateTime? exitedUtc, DateTime nowUtc)
    {
        var readyUtc = endedUtc + SessionSettleAfterEnd;
        if (exitedUtc is { } exited && exited + SessionSettleAfterExit > readyUtc) readyUtc = exited + SessionSettleAfterExit;
        var delay = readyUtc - nowUtc;
        return delay > TimeSpan.Zero ? delay : TimeSpan.Zero;
    }

    private static bool IsProcessRunning(int processId)
    {
        try
        {
            using var process = System.Diagnostics.Process.GetProcessById(processId);
            return !process.HasExited;
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
