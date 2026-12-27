using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Services;
using NetVsMcp.Vsix.Capabilities.Shared;

namespace NetVsMcp.Vsix.Tests.Debugging;

/// <summary>A command that needs a paused or a running program refuses the call as a request error.</summary>
[Collection(MockedVS.Collection)]
public sealed class DebuggerStateRequirementTests
{
    public DebuggerStateRequirementTests(GlobalServiceProvider services) => services.Reset();

    [Theory]
    [InlineData("continue", "must be paused")]
    [InlineData("step", "must be paused")]
    [InlineData("break", "must be running")]
    public async Task CommandsInDesignModeAreRefusedAndStartNothing(string command, string reason)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture(designMode: true);

        var error = await Assert.ThrowsAsync<InvalidDebuggerStateException>(() => Issue(fixture.Service, command));

        Assert.Contains(reason, error.Message);
        Assert.Equal(0, fixture.GoCalls);
    }

    private static Task Issue(DebuggerCapabilityService service, string command) => command switch
    {
        "continue" => service.ContinueAsync(CancellationToken.None),
        "step" => service.StepAsync(DebugStepKind.Over, CancellationToken.None),
        "break" => service.BreakAsync(CancellationToken.None),
        _ => throw new ArgumentOutOfRangeException(nameof(command))
    };
}
