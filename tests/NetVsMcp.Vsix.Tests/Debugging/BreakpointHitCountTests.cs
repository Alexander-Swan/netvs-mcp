using System;
using System.Threading.Tasks;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Sdk.TestFramework;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Debugging.Models;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Tests.Debugging;

[Collection(MockedVS.Collection)]
public sealed class BreakpointHitCountTests
{
    public BreakpointHitCountTests(GlobalServiceProvider services) => services.Reset();

    // S13-C010: the user changed the count in Visual Studio after breakpoint_set stored its own.
    [Fact]
    public async Task TheCountInVisualStudioWinsOverTheStoredOne()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        var tag = string.Empty;
        var point = DebuggerIntegrationFixture.Proxy<Breakpoint2>.Create(call => call.MethodName switch
        {
            "get_Tag" => tag,
            "set_Tag" => tag = (string)call.Args[0],
            "get_HitCountType" => dbgHitCountType.dbgHitCountTypeMultiple,
            "get_HitCountTarget" => 7,
            "get_Message" => string.Empty,
            "get_BreakWhenHit" => true,
            _ => throw new NotSupportedException(call.MethodName)
        });
        new BreakpointMetadata { HitCount = 2, HitCountType = "equals" }.ApplyTo(point);

        var metadata = BreakpointMetadata.FromBreakpoint(point);

        Assert.Equal(7, metadata.HitCount);
        Assert.Equal("multiple", metadata.HitCountType);
    }
}
