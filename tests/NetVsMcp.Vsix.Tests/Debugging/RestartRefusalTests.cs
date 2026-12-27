using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Shared;

namespace NetVsMcp.Vsix.Tests.Debugging;

/// <summary>Restart starts the startup project, so it refuses a session that runs another program.</summary>
[Collection(MockedVS.Collection)]
public sealed class RestartRefusalTests
{
    public RestartRefusalTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task AnAttachedSessionIsRefusedAndNotStopped()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = Fixture(designMode: true);
        await fixture.Service.InitializeAsync(CancellationToken.None);
        fixture.Service.StartByAttaching(fixture.HitTarget);

        var error = await Assert.ThrowsAsync<InvalidDebuggerStateException>(() => RestartAsync(fixture));

        Assert.Contains("attached to a running process", error.Message);
        AssertNothingHappened(fixture);
    }

    [Fact]
    public async Task ASessionStartedAfterTheAttachedOneCanRestart()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = Fixture(designMode: true);
        await fixture.Service.InitializeAsync(CancellationToken.None);
        fixture.Service.StartByAttaching(fixture.HitTarget);
        fixture.EndSession();
        await fixture.Service.StartAsync(CancellationToken.None);

        Assert.Equal("stopped", (await RestartAsync(fixture)).Outcome);
    }

    [Fact]
    public async Task ASessionCanRestartWhenTheAttachFailedOrJoinedIt()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = Fixture(designMode: true);
        await fixture.Service.InitializeAsync(CancellationToken.None);
        Assert.Throws<InvalidOperationException>(
            () => fixture.Service.StartByAttaching(() => throw new InvalidOperationException()));
        fixture.HitTarget();
        fixture.Service.StartByAttaching(() => { });

        Assert.Equal("stopped", (await RestartAsync(fixture)).Outcome);
    }

    [Fact]
    public async Task ATestExplorerSessionIsRefusedAndNotStopped()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = Fixture(designMode: false);
        fixture.Service.IsDebuggingExplorerTest = () => true;

        var error = await Assert.ThrowsAsync<InvalidDebuggerStateException>(() => RestartAsync(fixture));

        Assert.Contains("test_debug", error.Message);
        AssertNothingHappened(fixture);
    }

    /// <summary>A debugger that stops at a breakpoint after every start.</summary>
    private static DebuggerIntegrationFixture Fixture(bool designMode)
    {
        var fixture = new DebuggerIntegrationFixture(designMode);
        fixture.OnGo = fixture.HitTarget;
        fixture.OnRestart = () =>
        {
            fixture.EndSession();
            fixture.HitTarget();
        };
        return fixture;
    }

    private static Task<NetVsMcp.Vsix.Capabilities.Debugging.Models.DebuggerStateInfo> RestartAsync(DebuggerIntegrationFixture fixture) =>
        fixture.Service.RestartAsync(CancellationToken.None);

    private static void AssertNothingHappened(DebuggerIntegrationFixture fixture)
    {
        Assert.Equal(0, fixture.StopCalls);
        Assert.Equal(0, fixture.RestartCalls);
        Assert.Equal(0, fixture.GoCalls);
    }
}
