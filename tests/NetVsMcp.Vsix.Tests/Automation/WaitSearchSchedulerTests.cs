using System;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Capabilities.Automation;
using Xunit;

namespace NetVsMcp.Vsix.Tests.Automation;

public sealed class WaitSearchSchedulerTests
{
    private static TimeSpan Fast(TimeSpan current) => TimeSpan.FromMilliseconds(20);

    [Fact]
    public async Task RunAsync_ReturnsTheFirstFoundValue()
    {
        var calls = 0;
        var slots = new WaitSearchSlots();

        var outcome = await WaitSearchScheduler.RunAsync<int>(
            _ => Task.FromResult<int?>(Interlocked.Increment(ref calls) >= 3 ? 42 : null),
            TimeSpan.FromSeconds(5), slots, 4, Fast, CancellationToken.None);

        Assert.Equal(WaitSearchOutcomeKind.Found, outcome.Kind);
        Assert.Equal(42, outcome.Value);
        Assert.Equal(0, slots.Live);
    }

    [Fact]
    public async Task RunAsync_NeverRunsMoreWorkersThanSlotsWhenSearchesIgnoreCancellation()
    {
        // Waits without holding a thread: the thread pool of a small machine has none to spare for four of them.
        using var release = new SemaphoreSlim(0);
        var slots = new WaitSearchSlots();
        var running = 0;
        var peak = 0;

        async Task<int?> BlockedAsync(CancellationToken _)
        {
            var now = Interlocked.Increment(ref running);
            InterlockedMax(ref peak, now);
            await release.WaitAsync();  // a UIA call stuck in the provider: cancellation is not observed
            Interlocked.Decrement(ref running);
            return null;
        }

        // Ends the wait only once all four run: a busy machine can take long to start them.
        using var stop = new CancellationTokenSource();
        var first = WaitSearchScheduler.RunAsync<int>(BlockedAsync, TimeSpan.FromMinutes(1), slots, 4, Fast, stop.Token);
        await WaitUntilAsync(() => Volatile.Read(ref peak) >= 4);
        await Task.Delay(200);  // time in which a fifth would start
        stop.Cancel();
        await Task.WhenAny(first);

        Assert.True(first.IsCanceled);
        Assert.Equal(4, peak);
        Assert.Equal(4, slots.Live);

        // A later wait cannot start more workers while the stuck ones hold their slots.
        var second = await WaitSearchScheduler.RunAsync<int>(BlockedAsync, TimeSpan.FromMilliseconds(200), slots, 4, Fast,
            CancellationToken.None);
        Assert.Equal(WaitSearchOutcomeKind.Starved, second.Kind);
        Assert.Equal(4, peak);

        release.Release(4);
        await WaitUntilAsync(() => slots.Live == 0);
    }

    [Fact]
    public async Task RunAsync_CancelsTheOldestSearchWhenSlotsAreFull()
    {
        var slots = new WaitSearchSlots();
        var started = 0;
        var canceled = 0;

        async Task<int?> CooperativeAsync(CancellationToken ct)
        {
            var n = Interlocked.Increment(ref started);
            try
            {
                await Task.Delay(Timeout.Infinite, ct);
            }
            catch (OperationCanceledException)
            {
                Interlocked.Increment(ref canceled);
                throw;
            }

            return n;
        }

        var outcome = await WaitSearchScheduler.RunAsync<int>(CooperativeAsync, TimeSpan.FromMilliseconds(500), slots, 2, Fast,
            CancellationToken.None);

        Assert.Equal(WaitSearchOutcomeKind.TimedOut, outcome.Kind);
        Assert.True(started > 2, $"started {started}: a canceled search's slot should be reused");
        await WaitUntilAsync(() => slots.Live == 0);
        Assert.Equal(started, Volatile.Read(ref canceled));
    }

    [Fact]
    public async Task RunAsync_KeepsSearchingAfterAFailure()
    {
        var calls = 0;
        var slots = new WaitSearchSlots();

        // As when a program starts: UI Automation fails with "Unrecognized error" until its window is ready.
        var outcome = await WaitSearchScheduler.RunAsync<int>(
            _ => Interlocked.Increment(ref calls) < 3
                ? throw new System.Runtime.InteropServices.COMException("Unrecognized error")
                : Task.FromResult<int?>(42),
            TimeSpan.FromSeconds(5), slots, 4, Fast, CancellationToken.None);

        Assert.Equal(WaitSearchOutcomeKind.Found, outcome.Kind);
        Assert.Equal(42, outcome.Value);
        Assert.Null(outcome.Failure);
        await WaitUntilAsync(() => slots.Live == 0);
    }

    [Fact]
    public async Task RunAsync_ReportsTheFailureOfTheLastSearchWhenItTimesOut()
    {
        var slots = new WaitSearchSlots();

        var outcome = await WaitSearchScheduler.RunAsync<int>(
            _ => throw new InvalidOperationException("provider failed"),
            TimeSpan.FromMilliseconds(200), slots, 4, Fast, CancellationToken.None);

        Assert.Equal(WaitSearchOutcomeKind.TimedOut, outcome.Kind);
        Assert.Equal("provider failed", outcome.Failure?.Message);
        await WaitUntilAsync(() => slots.Live == 0);
    }

    [Fact]
    public async Task RunAsync_ForgetsAFailureOnceASearchWorks()
    {
        var calls = 0;

        var outcome = await WaitSearchScheduler.RunAsync<int>(
            _ => Interlocked.Increment(ref calls) == 1
                ? throw new InvalidOperationException("provider failed")
                : Task.FromResult<int?>(null),
            TimeSpan.FromMilliseconds(300), new WaitSearchSlots(), 4, Fast, CancellationToken.None);

        Assert.Equal(WaitSearchOutcomeKind.TimedOut, outcome.Kind);
        Assert.True(calls > 1);
        Assert.Null(outcome.Failure);
    }

    [Fact]
    public async Task RunAsync_HonorsCallerCancellation()
    {
        var slots = new WaitSearchSlots();
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => WaitSearchScheduler.RunAsync<int>(
            async ct => { await Task.Delay(Timeout.Infinite, ct); return null; },
            TimeSpan.FromSeconds(30), slots, 4, Fast, cts.Token));
        await WaitUntilAsync(() => slots.Live == 0);
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while ((current = Volatile.Read(ref target)) < value && Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }

    private static async Task WaitUntilAsync(Func<bool> condition)
    {
        for (var i = 0; i < 200 && !condition(); i++)
            await Task.Delay(25);
        Assert.True(condition());
    }
}
