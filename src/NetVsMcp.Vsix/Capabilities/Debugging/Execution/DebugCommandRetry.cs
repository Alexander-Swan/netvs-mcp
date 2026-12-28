using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Execution;

internal static class DebugCommandRetry
{
    // EnvDTE reports this rejection while the debugger is still settling a mode
    // transition, even after CurrentMode and OnEnterBreakMode report a pause.
    internal const int MethodUnavailable = unchecked((int)0x89711007);
    internal const int MaxAttempts = 20;

    // Starting a session right after a solution opens waits for its projects to finish loading (a C++ project can
    // keep the debugger busy for seconds); nothing runs yet, so retrying the launch longer replays nothing.
    internal const int MaxLaunchAttempts = 100;

    public static async Task ExecuteAsync(Func<CancellationToken, Task> issue, CancellationToken cancellationToken,
        Func<CancellationToken, Task>? delay = null, int maxAttempts = MaxAttempts)
    {
        for (var attempt = 1; ; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                await issue(cancellationToken).ConfigureAwait(false);
                return;
            }
            catch (COMException ex) when (ex.ErrorCode == MethodUnavailable && attempt < maxAttempts)
            {
                // The caller must revalidate its command and mode on the UI thread
                // before every attempt. Never replay a successfully issued command.
                await (delay is null ? Task.Delay(100, cancellationToken) : delay(cancellationToken)).ConfigureAwait(false);
            }
        }
    }
}
