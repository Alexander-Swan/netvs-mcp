using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace NetVsMcp.Vsix.Capabilities.Automation;

/// <summary>Counts wait searches whose worker is still running. A canceled search keeps its slot until its worker
/// returns: a UI Automation call blocked in a slow or hung provider cannot observe cancellation.</summary>
internal sealed class WaitSearchSlots
{
    private int live;

    public int Live => Volatile.Read(ref live);

    public bool TryAcquire(int max)
    {
        while (true)
        {
            var current = Volatile.Read(ref live);
            if (current >= max)
                return false;
            if (Interlocked.CompareExchange(ref live, current + 1, current) == current)
                return true;
        }
    }

    public void Release() => Interlocked.Decrement(ref live);
}

internal enum WaitSearchOutcomeKind
{
    Found,
    TimedOut,
    /// <summary>No search could start: every slot was held by workers that had not returned.</summary>
    Starved,
}

internal readonly struct WaitSearchOutcome<T>
    where T : struct
{
    public WaitSearchOutcome(WaitSearchOutcomeKind kind, T? value = null, Exception? failure = null)
    {
        Kind = kind;
        Value = value;
        Failure = failure;
    }

    public WaitSearchOutcomeKind Kind { get; }
    public T? Value { get; }

    /// <summary>Why the last search failed, or null when it ran to its end and found nothing.</summary>
    public Exception? Failure { get; }
}

/// <summary>Runs repeated searches until one finds a value or the timeout passes. Searches start at intervals that
/// grow by <paramref name="nextInterval"/>; at most <c>maxLive</c> workers run at once across all waits sharing
/// <see cref="WaitSearchSlots"/>. When the slots are full, the oldest search of this wait is canceled and the next one
/// starts only once a worker has actually returned. A search that fails does not end the wait: UI Automation fails now
/// and then while the target creates its window.</summary>
internal static class WaitSearchScheduler
{
    private static readonly TimeSpan SlotRetry = TimeSpan.FromMilliseconds(50);

    public static async Task<WaitSearchOutcome<T>> RunAsync<T>(Func<CancellationToken, Task<T?>> search, TimeSpan timeout,
        WaitSearchSlots slots, int maxLive, Func<TimeSpan, TimeSpan> nextInterval, CancellationToken cancellationToken)
        where T : struct
    {
        var clock = Stopwatch.StartNew();
        using var abandon = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var searches = new List<Search<T>>();
        var interval = TimeSpan.Zero;
        var nextStart = TimeSpan.Zero;
        var started = false;
        Exception? failure = null;
        try
        {
            while (clock.Elapsed < timeout)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (clock.Elapsed >= nextStart)
                {
                    if (slots.TryAcquire(maxLive))
                    {
                        searches.Add(Start(search, slots, abandon.Token));
                        started = true;
                        interval = nextInterval(interval);
                        nextStart = clock.Elapsed + interval;
                    }
                    else
                    {
                        // Ask this wait's oldest search to stop; its slot frees when its worker returns.
                        if (searches.FirstOrDefault(s => !s.Stop.IsCancellationRequested) is { } oldest)
                            await oldest.Stop.CancelAsync().ConfigureAwait(false);
                        nextStart = clock.Elapsed + SlotRetry;
                    }
                }

                var untilNext = (nextStart < timeout ? nextStart : timeout) - clock.Elapsed;
                var pause = Task.Delay(untilNext > TimeSpan.Zero ? untilNext : TimeSpan.FromMilliseconds(1), cancellationToken);
                await Task.WhenAny(searches.Select(s => (Task)s.Task).Append(pause)).ConfigureAwait(false);
                foreach (var done in searches.Where(s => s.Task.IsCompleted).ToArray())
                {
                    searches.Remove(done);
                    done.Stop.Dispose();
                    if (done.Task.IsFaulted)
                        failure = done.Task.Exception?.InnerException;
                    if (done.Task.Status != TaskStatus.RanToCompletion)
                        continue;
                    failure = null;
#pragma warning disable VSTHRD103 // The search has completed: reading its result does not block.
                    if (done.Task.Result is { } value)
                        return new WaitSearchOutcome<T>(WaitSearchOutcomeKind.Found, value);
#pragma warning restore VSTHRD103
                }
            }
        }
        finally
        {
            await abandon.CancelAsync().ConfigureAwait(false);
            foreach (var pending in searches)
            {
                var stop = pending.Stop;
                _ = pending.Task.ContinueWith(t => { _ = t.Exception; stop.Dispose(); }, CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            }
        }

        return new WaitSearchOutcome<T>(started ? WaitSearchOutcomeKind.TimedOut : WaitSearchOutcomeKind.Starved,
            failure: failure);
    }

    private static Search<T> Start<T>(Func<CancellationToken, Task<T?>> search, WaitSearchSlots slots, CancellationToken abandon)
        where T : struct
    {
        var stop = CancellationTokenSource.CreateLinkedTokenSource(abandon);
        var token = stop.Token;
        var task = Task.Run(async () =>
        {
            try { return await search(token).ConfigureAwait(false); }
            finally { slots.Release(); }
        }, CancellationToken.None);
        return new Search<T>(task, stop);
    }

    private sealed class Search<T>
        where T : struct
    {
        public Search(Task<T?> task, CancellationTokenSource stop)
        {
            Task = task;
            Stop = stop;
        }

        public Task<T?> Task { get; }
        public CancellationTokenSource Stop { get; }
    }
}
