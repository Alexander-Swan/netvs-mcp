using System.Text.Json;
using NetVsMcp.Contracts.Debugging;

namespace NetVsMcp.Broker.Tests.ToolServices.Discovery;

public sealed class CompactOutputToolServiceTests : BrokerToolServiceTestBase
{
    [Theory]
    [InlineData("session", "vs-2")]
    [InlineData("session", "Second")]
    [InlineData("sessionId", "vs-2")]
    public void ResponsePathsUseTheSelectedSessionNotTheActiveOne(string argument, string value)
    {
        var runtime = CreateRuntime();
        runtime.Sessions.Register(CreateRegistration("vs-1", "First", @"C:\Code\First\First.slnx", isActive: true));
        runtime.Sessions.Register(CreateRegistration("vs-2", "Second", @"C:\Code\Second\Second.slnx", isActive: false));
        var arguments = new Dictionary<string, JsonElement> { [argument] = JsonSerializer.SerializeToElement(value) };
        Assert.Equal(@"C:\Code\Second\Second.slnx", runtime.Tools.GetResponseSolutionPath(arguments));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompactSnapshotAndWaitPreservePauseGuards(bool wait)
    {
        var runtime = CreateRuntime();
        var state = new DebuggerStateInfo("dbgBreakMode", Outcome: "stopped", Generation: 2, StopId: "pause-compact");
        var rpc = new FakeVisualStudioSessionRpc("Editor.cs")
        {
            DebugStatusHandler = _ => Task.FromResult(state),
            FrameInspectionHandler = (_, _) => Task.FromResult(new DebugFrameInspectionResult(state, new(state, []), [], null, new(state, [], true)))
        };
        runtime.Sessions.Register(CreateRegistration("vs-1", "Fixture"));
        runtime.Connections.AddOrUpdate("vs-1", rpc);
        var result = wait
            ? await runtime.Tools.DebugWaitForBreak(include: ["callStack", "locals"], sessionId: "vs-1", expectedStopId: state.StopId, expectedGeneration: 2)
            : await runtime.Tools.DebugSnapshot(include: ["callStack", "locals"], sessionId: "vs-1", expectedStopId: state.StopId, expectedGeneration: 2);
        Assert.True(result.Success);
        Assert.Equal(state, result.Value!.State);
        Assert.Equal(state, result.Value.CallStack!.State);
        Assert.Equal(state, result.Value.Locals!.State);
        Assert.Equal(state.StopId, rpc.LastFrameInspectionRequest!.ExpectedStopId);
        Assert.Equal(2, rpc.LastFrameInspectionRequest.ExpectedGeneration);
    }

}
