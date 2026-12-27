using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Contracts.Build;
using NetVsMcp.Vsix.Capabilities.Shared;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class DebuggerStartBuildTests
{
    private static readonly BuildDiagnosticsCapture Failed =
        new([new ErrorListItemInfo("CS1002: ; expected", "Program.cs", 5, 9, "Error", null)]);

    public DebuggerStartBuildTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task FailedBuildReturnsItsErrorsAndStartsNothing()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture(designMode: true);
        fixture.Service.BuildStartupProjects = _ => Task.FromResult<BuildDiagnosticsCapture?>(Failed);

        var result = await fixture.Service.StartAsync(CancellationToken.None);

        Assert.Equal(0, fixture.GoCalls);
        Assert.Equal("dbgDesignMode", result.Mode);
        Assert.Equal("buildFailed", result.Outcome);
        Assert.Same(Failed, result.BuildErrors);
    }

    [Fact]
    public async Task CanceledBuildIsNoFailedBuildAndStartsNothing()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture(designMode: true);
        fixture.Service.BuildStartupProjects = _ => Task.FromResult<BuildDiagnosticsCapture?>(new([], Canceled: true));

        var result = await fixture.Service.StartAsync(CancellationToken.None);

        Assert.Equal(0, fixture.GoCalls);
        Assert.Equal("buildCanceled", result.Outcome);
    }

    [Fact]
    public async Task SuccessfulBuildComesBeforeTheLaunch()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture(designMode: true);
        fixture.OnGo = fixture.HitTarget;
        var launchesBeforeBuild = -1;
        fixture.Service.BuildStartupProjects = _ =>
        {
            launchesBeforeBuild = fixture.GoCalls;
            return Task.FromResult<BuildDiagnosticsCapture?>(null);
        };

        var result = await fixture.Service.StartAsync(CancellationToken.None);

        Assert.Equal(0, launchesBeforeBuild);
        Assert.Equal(1, fixture.GoCalls);
        Assert.Null(result.BuildErrors);
    }

    [Fact]
    public async Task SolutionReplacedDuringTheBuildIsNotStarted()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture(designMode: true);
        fixture.Service.BuildStartupProjects = _ =>
        {
            fixture.SolutionPath = @"C:\Other\Other.slnx";
            return Task.FromResult<BuildDiagnosticsCapture?>(null);
        };

        await Assert.ThrowsAsync<StaleDebugContextException>(() => fixture.Service.StartAsync(CancellationToken.None));

        Assert.Equal(0, fixture.GoCalls);
    }

    [Fact]
    public async Task RestartReturnsTheErrorsOfAFailedBuildAndStartsNothing()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.Service.BuildStartupProjects = _ => Task.FromResult<BuildDiagnosticsCapture?>(Failed);

        var result = await fixture.Service.RestartAsync(CancellationToken.None);

        Assert.Equal(1, fixture.StopCalls);
        Assert.Equal(0, fixture.GoCalls);
        Assert.Same(Failed, result.BuildErrors);
    }

    [Fact]
    public async Task ContinuingAPausedProgramDoesNotBuild()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnGo = fixture.HitTarget;
        var builds = 0;
        fixture.Service.BuildStartupProjects = _ => { builds++; return Task.FromResult<BuildDiagnosticsCapture?>(Failed); };

        await fixture.Service.StartAsync(CancellationToken.None);

        Assert.Equal(0, builds);
        Assert.Equal(1, fixture.GoCalls);
    }
}
