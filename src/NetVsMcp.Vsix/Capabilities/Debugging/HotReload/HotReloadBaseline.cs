using System;
using System.Threading;
using System.Threading.Tasks;

namespace NetVsMcp.Vsix.Capabilities.Debugging.HotReload;

internal enum HotReloadBaselineAttempt
{
    NotReady,
    Accepted,
    Unavailable
}

internal static class HotReloadBaseline
{
    internal const int MaxAttempts = 50;

#pragma warning disable VSTHRD003 // This is an external event signal, not a joinable VS operation; all waits resume off the UI context.
    internal static async Task<bool> WaitForInitializationAsync(Task<bool> started, TimeSpan timeout, CancellationToken cancellationToken)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        try
        {
            if (await Task.WhenAny(started, Task.Delay(timeout, deadline.Token)).ConfigureAwait(false) == started)
                return await started.ConfigureAwait(false);
            cancellationToken.ThrowIfCancellationRequested();
            return false;
        }
        catch (Exception) when (!cancellationToken.IsCancellationRequested) { return false; }
        finally { await deadline.CancelAsync().ConfigureAwait(false); }
    }

#pragma warning restore VSTHRD003

    internal static HotReloadBaselineAttempt Attempt(Func<bool> isCurrentSession, Func<bool> isAvailable, Action issue)
    {
        if (!isCurrentSession()) return HotReloadBaselineAttempt.Unavailable;
        try
        {
            if (!isAvailable()) return HotReloadBaselineAttempt.NotReady;
        }
        catch (ArgumentException) { return HotReloadBaselineAttempt.Unavailable; }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            // Availability queries cannot have applied changes.
            return HotReloadBaselineAttempt.NotReady;
        }
        try { issue(); }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            return IsRejectedBeforeExecution(ex) ? HotReloadBaselineAttempt.NotReady : HotReloadBaselineAttempt.Unavailable;
        }
        return HotReloadBaselineAttempt.Accepted;
    }

    // The callback checks session identity before every query/issue. Accepted requests
    // are never replayed: ExecuteCommand does not expose asynchronous apply completion.
    // Returns whether a request was issued.
    internal static async Task<bool> InitializeAsync(Func<CancellationToken, Task<HotReloadBaselineAttempt>> attempt,
        CancellationToken cancellationToken, Func<CancellationToken, Task>? delay = null)
    {
        delay ??= ct => Task.Delay(100, ct);
        for (var index = 0; index < MaxAttempts; index++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var outcome = await attempt(cancellationToken);
            if (outcome != HotReloadBaselineAttempt.NotReady) return outcome == HotReloadBaselineAttempt.Accepted;
            if (index + 1 < MaxAttempts) await delay(cancellationToken);
        }

        return false;
    }

    internal static bool IsRejectedBeforeExecution(Exception exception) =>
        exception is System.Runtime.InteropServices.COMException com && com.ErrorCode == unchecked((int)0x89711007) ||
        exception is InvalidOperationException or System.Runtime.InteropServices.COMException &&
        // DTE names the refused command in every display language ("Command "Debug.ApplyCodeChanges"
        // is not available." / "Команда "Debug.ApplyCodeChanges" недоступна."), quoted with whatever
        // marks that language uses; a failure inside the command does not name it.
        NamesCommand(exception.Message, "Debug.ApplyCodeChanges");

    private static bool NamesCommand(string? message, string command)
    {
        if (message is null) return false;
        for (var index = message.IndexOf(command, StringComparison.Ordinal); index >= 0;
             index = message.IndexOf(command, index + 1, StringComparison.Ordinal))
        {
            var end = index + command.Length;
            var before = index - 1;
            while (before >= 0 && char.IsWhiteSpace(message[before])) before--;
            while (end < message.Length && char.IsWhiteSpace(message[end])) end++;
            if (before >= 0 && end < message.Length && IsQuote(message[before]) && IsQuote(message[end])) return true;
        }

        return false;
    }

    private static bool IsQuote(char c) =>
        c is '"' or '\'' or '«' or '»' or '„' or '“' or '”' or '‘' or '’' or '「' or '」' or '『' or '』' or '‹' or '›';
}
