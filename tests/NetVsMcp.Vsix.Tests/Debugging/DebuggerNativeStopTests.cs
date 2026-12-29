using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Models;

namespace NetVsMcp.Vsix.Tests.Debugging;

// Regression: Visual Studio's C++ debugger crashed when its process ended right after a value was read.
[Collection(MockedVS.Collection)]
public sealed class DebuggerNativeStopTests
{
    public DebuggerNativeStopTests(GlobalServiceProvider services) => services.Reset();

    [Theory]
    [InlineData("stop", "C++", true)]
    [InlineData("restart", "C++", true)]
    [InlineData("terminate", "C++", true)]
    [InlineData("stop", "C#", false)]
    [InlineData("restart", "C#", false)]
    [InlineData("terminate", "C#", false)]
    public async Task OnlyACppProcessEndsAfterAPause(string call, string language, bool pause)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        using var fixture = new DebuggerIntegrationFixture { Language = language };
        var clock = Stopwatch.StartNew();
        TimeSpan? ended = null;
        fixture.OnStop = () => { ended = clock.Elapsed; fixture.EndSession(); };
        fixture.OnTerminate = () => ended = clock.Elapsed;
        fixture.OnGo = fixture.HitTarget;

        if (call == "stop") await fixture.Service.StopAsync(CancellationToken.None);
        else if (call == "restart") await fixture.Service.RestartAsync(CancellationToken.None);
        else await fixture.Service.TerminateAsync(new ProcessTerminateRequest { ProcessId = fixture.ProcessId }, CancellationToken.None);

        Assert.NotNull(ended);
        Assert.Equal(pause, ended >= TimeSpan.FromSeconds(1.4));
    }
}
