using System;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Capabilities.Navigation;

namespace NetVsMcp.Vsix.Tests.Navigation;

public class SolutionLoadWaiterTests
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);

    [Fact]
    public async Task AnswersOnlyAfterTheSolutionHasLoaded()
    {
        using var loaded = new SemaphoreSlim(0);
        var wait = SolutionLoadWaiter.WaitAsync(() => loaded.WaitAsync(), Long, CancellationToken.None);

        Assert.False(wait.IsCompleted);
        loaded.Release();
        await wait;
    }

    [Fact]
    public async Task ReportsASolutionThatIsStillLoadingAsAnError()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => SolutionLoadWaiter.WaitAsync(
            () => Task.Delay(Timeout.Infinite), TimeSpan.FromMilliseconds(20), CancellationToken.None));

        Assert.Equal(SolutionLoadWaiter.StillLoadingMessage, error.Message);
    }

    [Fact]
    public async Task StopsWaitingWhenTheRequestIsCancelled()
    {
        using var cancelled = new CancellationTokenSource(20);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SolutionLoadWaiter.WaitAsync(
            () => Task.Delay(Timeout.Infinite), Long, cancelled.Token));
    }

    [Theory]
    [InlineData(@"C:\work\App.sln", true)]
    [InlineData(@"C:\work\App.SLNX", true)]
    [InlineData(@"C:\work\App.slnf", true)]
    [InlineData(@"C:\work", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void WaitsOnlyForSolutionFiles(string? path, bool expected) =>
        Assert.Equal(expected, SolutionLoadWaiter.IsSolutionFile(path));

    [Fact]
    public async Task ASolutionWhoseLoadDoesNotEndCanStillBeClosed() =>
        await SolutionLoadWaiter.WaitBeforeCloseAsync(() => SolutionLoadWaiter.WaitAsync(
            () => new TaskCompletionSource<bool>().Task, TimeSpan.FromMilliseconds(20), CancellationToken.None));

    [Fact]
    public async Task ACancelledCallClosesNothing() =>
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => SolutionLoadWaiter.WaitBeforeCloseAsync(
            () => throw new OperationCanceledException()));
}
