using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Models;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class ProcessControlTests
{
    private const int StillAttaching = unchecked((int)0x80040111);

    public ProcessControlTests(GlobalServiceProvider services) => services.Reset();

    // Visual Studio goes on attaching for a moment after debug_attach returned.
    [Fact]
    public async Task TerminateWaitsUntilTheAttachIsComplete()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnTerminate = () =>
        {
            if (fixture.TerminateCalls < 3)
                throw new COMException("The debugger is still attaching to the process.", StillAttaching);
        };

        var result = await fixture.Service.TerminateAsync(new ProcessTerminateRequest { ProcessId = 123 }, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal(3, fixture.TerminateCalls);
    }

    [Fact]
    public async Task ARefusedTerminateGivesTheReasonOfVisualStudio()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        fixture.OnTerminate = () => throw new COMException("Access is denied.", unchecked((int)0x80070005));

        var result = await fixture.Service.TerminateAsync(new ProcessTerminateRequest { ProcessId = 123 }, CancellationToken.None);

        Assert.False(result.Success);
        Assert.Contains("Access is denied.", result.Message);
        Assert.Equal(1, fixture.TerminateCalls);
    }

    // Otherwise a debug_start right after it meets the session that is ending.
    [Fact]
    public async Task DetachReturnsWhenTheSessionHasEnded()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture();
        await fixture.Service.InitializeAsync(CancellationToken.None);
        fixture.OnDetach = () => _ = EndSoonAsync(fixture);

        var result = await fixture.Service.DetachAsync(new ProcessDetachRequest { ProcessId = 123 }, CancellationToken.None);

        Assert.True(result.Success, result.Message);
        Assert.Equal("dbgDesignMode", result.State!.Mode);
    }

    private static async Task EndSoonAsync(DebuggerIntegrationFixture fixture)
    {
        await Task.Delay(200);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        fixture.EndSession();
    }
}
