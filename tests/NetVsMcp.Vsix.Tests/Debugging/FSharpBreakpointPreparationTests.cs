using System;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;
using Xunit;

namespace NetVsMcp.Vsix.Tests.Debugging;

public sealed class FSharpBreakpointPreparationTests
{
    private static readonly TimeSpan Long = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan Short = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(1);

    [Theory]
    [InlineData(@"C:\work\Program.fs", true)]
    [InlineData(@"C:\work\SCRIPT.FSX", true)]
    [InlineData(@"C:\work\Program.cs", false)]
    [InlineData(@"C:\work\Module.vb", false)]
    public void OnlyFSharpSourceIsPrepared(string file, bool expected) =>
        Assert.Equal(expected, FSharpBreakpointPreparation.IsFSharp(file));

    [Fact]
    public async Task AsksAgainUntilTheEditorFindsTheLocation()
    {
        var asked = 0;

        await FSharpBreakpointPreparation.WaitAsync(_ => Task.FromResult(++asked == 3), () => false, Long, Long, Pause, default);

        Assert.Equal(3, asked);
    }

    [Fact]
    public async Task AReadyEditorIsAskedOnce()
    {
        var asked = 0;

        await FSharpBreakpointPreparation.WaitAsync(_ => { asked++; return Task.FromResult(false); }, () => true, Long, Long, Pause, default);

        Assert.Equal(1, asked);
    }

    [Fact]
    public async Task LeavesALocationThatIsNeverFoundToVisualStudio() =>
        await FSharpBreakpointPreparation.WaitAsync(_ => Task.FromResult(false), () => false, Long, Short, Pause, default);

    [Fact]
    public async Task AnEditorThatDoesNotAnswerIsAnErrorAndTheQuestionIsCancelled()
    {
        var cancelled = new TaskCompletionSource<bool>();

        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => FSharpBreakpointPreparation.WaitAsync(
            async token =>
            {
                using (token.Register(() => cancelled.TrySetResult(true))) return !await cancelled.Task;
            },
            () => false, Short, Short, Pause, default));

        Assert.Contains("not ready yet", error.Message);
        Assert.True(await cancelled.Task);
    }

    [Fact]
    public async Task AsksAgainWhenTheEditorDoesNotKnowTheProjectYet()
    {
        var asked = 0;

        await FSharpBreakpointPreparation.WaitAsync(
            _ => ++asked == 3 ? Task.FromResult(true) : throw new OperationCanceledException("FSharp project options not found."),
            () => false, Long, Long, Pause, default);

        Assert.Equal(3, asked);
    }

    [Fact]
    public async Task SaysHowToGoOnWhenTheEditorHasLostTheProject()
    {
        var error = await Assert.ThrowsAsync<InvalidOperationException>(() => FSharpBreakpointPreparation.WaitAsync(
            _ => throw new OperationCanceledException("FSharp project options not found."),
            () => true, Long, Short, Pause, default));

        Assert.Contains("Restart Visual Studio", error.Message);
    }

    [Fact]
    public async Task StopsWhenTheCallIsCancelled()
    {
        using var call = new CancellationTokenSource();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => FSharpBreakpointPreparation.WaitAsync(
            _ => { call.Cancel(); return Task.FromResult(false); }, () => false, Long, Long, Pause, call.Token));
    }
}
