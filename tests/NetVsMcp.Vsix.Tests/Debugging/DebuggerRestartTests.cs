using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Services;
using NetVsMcp.Vsix.Capabilities.Shared;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class DebuggerRestartTests
{
    public DebuggerRestartTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task RestartStopsTheSessionAndStartsANewOne()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnGo = fixture.HitTarget;

        var result = await fixture.Service.RestartAsync(CancellationToken.None);

        Assert.Equal("stopped", result.Outcome);
        Assert.Equal(1, fixture.StopCalls);
        Assert.Equal(1, fixture.GoCalls);
        Assert.Equal(0, fixture.RestartCalls);
    }

    [Fact]
    public async Task CanceledRestartDoesNotIssueASecondLaunch()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        using var stop = new CancellationTokenSource();
        var restarting = fixture.Service.RestartAsync(stop.Token);
        stop.Cancel();
        try { await restarting; Assert.Fail("The canceled restart wait completed successfully."); }
        catch (System.OperationCanceledException) { }
        Assert.Equal(1, fixture.StopCalls);
        Assert.True(fixture.GoCalls <= 1);
        Assert.Equal(0, fixture.RestartCalls);
    }

    [Fact]
    public async Task RestartDoesNotStartDebuggingForAReplacementSolution()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnStop = () =>
        {
            fixture.EndSession();
            fixture.SolutionPath = @"C:\Other\Other.slnx";
        };
        await Assert.ThrowsAsync<StaleDebugContextException>(() => fixture.Service.RestartAsync(CancellationToken.None));
        Assert.Equal(1, fixture.StopCalls);
        Assert.Equal(0, fixture.GoCalls);
    }

    [Fact]
    public async Task StartDoesNotWaitForAnAttachedProgramThatGoesOn()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var self = System.Diagnostics.Process.GetCurrentProcess();
        using var fixture = new DebuggerIntegrationFixture(designMode: true) { ProcessId = self.Id };
        fixture.OnGo = fixture.HitTarget;
        await fixture.Service.InitializeAsync(CancellationToken.None);
        fixture.Service.StartByAttaching(fixture.HitTarget);
        fixture.EndSession();

        var clock = System.Diagnostics.Stopwatch.StartNew();
        await fixture.Service.StartAsync(CancellationToken.None);

        Assert.InRange(clock.Elapsed.TotalSeconds, 0, 6);
    }

    [Theory]
    [InlineData(0.0, null, 2000)]
    [InlineData(0.5, null, 1500)]
    [InlineData(0.5, 1.8, 2300)]
    [InlineData(3.0, null, 0)]
    [InlineData(3.0, 2.5, 500)]
    public void NewStartWaitsForThePreviousSessionToSettle(double secondsSinceEnd, double? exitAfterEndSeconds, int expectedMilliseconds)
    {
        var ended = new System.DateTime(2026, 1, 1, 0, 0, 0, System.DateTimeKind.Utc);
        System.DateTime? exited = exitAfterEndSeconds is { } exit ? ended.AddSeconds(exit) : null;

        var delay = DebuggerCapabilityService.SessionSettleDelay(ended, exited, ended.AddSeconds(secondsSinceEnd));

        Assert.Equal(expectedMilliseconds, (int)System.Math.Round(delay.TotalMilliseconds));
    }
}
