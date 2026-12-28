using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;

namespace NetVsMcp.Vsix.Tests.Debugging;

/// <summary>Visual Studio enables the apply command a moment after an edit.</summary>
[Collection(MockedVS.Collection)]
public sealed class HotReloadAvailabilityTests
{
    public HotReloadAvailabilityTests(GlobalServiceProvider services) => services.Reset();

    [Fact]
    public async Task ApplyWaitsUntilTheCommandIsAvailable()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        var available = DateTime.UtcNow.AddMilliseconds(500);
        Refuse(fixture, () => DateTime.UtcNow < available);

        var result = await fixture.Service.ApplyHotReloadAsync(CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal(1, fixture.BaselineCalls);
    }

    [Fact]
    public async Task ApplyFailsWhenTheCommandNeverBecomesAvailable()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        Refuse(fixture, () => true);

        var result = await fixture.Service.ApplyHotReloadAsync(CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains("not available", result.Message);
    }

    /// <summary>Visual Studio refuses the command while the condition holds.</summary>
    private static void Refuse(DebuggerIntegrationFixture fixture, Func<bool> condition)
    {
        fixture.IsCommandAvailable = () => !condition();
        fixture.OnBaselineApply = () =>
        {
            if (condition()) throw new COMException("Command \"Debug.ApplyCodeChanges\" is not available.");
        };
    }
}
