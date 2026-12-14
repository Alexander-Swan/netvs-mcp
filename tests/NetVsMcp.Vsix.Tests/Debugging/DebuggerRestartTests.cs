using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Shared;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class DebuggerRestartTests
{
    public DebuggerRestartTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task RestartWaitsForANewGenerationAfterTheDesignModeNotification()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnRestart = fixture.EndSession;

        var restarting = fixture.Service.RestartAsync(CancellationToken.None);
        Assert.Equal(1, fixture.RestartCalls);
        Assert.Equal(0, fixture.GoCalls);
        Assert.False(restarting.IsCompleted);

        fixture.HitTarget();
        var result = await restarting;
        Assert.Equal("stopped", result.Outcome);
        Assert.Equal(1, fixture.RestartCalls);
        Assert.Equal(0, fixture.GoCalls);
    }

    [Fact]
    public async Task CanceledRestartDoesNotIssueASecondLaunch()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        using var stop = new CancellationTokenSource();
        fixture.OnRestart = fixture.EndSession;
        var restarting = fixture.Service.RestartAsync(stop.Token);
        stop.Cancel();
        try { await restarting; Assert.Fail("The canceled restart wait completed successfully."); }
        catch (System.OperationCanceledException) { }
        Assert.Equal(1, fixture.RestartCalls);
        Assert.Equal(0, fixture.GoCalls);
    }

    [Fact]
    public async Task RestartDoesNotReportSuccessForAReplacementSolution()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnRestart = () =>
        {
            fixture.EndSession();
            fixture.SolutionPath = @"C:\Other\Other.slnx";
            fixture.HitTarget();
        };
        await Assert.ThrowsAsync<StaleDebugContextException>(() => fixture.Service.RestartAsync(CancellationToken.None));
        Assert.Equal(1, fixture.RestartCalls);
        Assert.Equal(0, fixture.GoCalls);
    }
}
