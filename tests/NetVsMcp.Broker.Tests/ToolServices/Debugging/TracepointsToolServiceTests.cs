using NetVsMcp.Contracts.Debugging;

namespace NetVsMcp.Broker.Tests.ToolServices.Debugging;

public sealed class TracepointsToolServiceTests : BrokerToolServiceTestBase
{
    [Theory]
    [InlineData("exact name", null)]
    [InlineData(null, "pricing")]
    [InlineData(null, "")]
    public async Task RemoveRoutesOnePointOrGroupAndForwardsOptionalDump(string? name, string? group)
    {
        var runtime = CreateRuntime();
        runtime.Sessions.Register(CreateRegistration("vs-1", "NetVsMcp"));
        var rpc = new FakeVisualStudioSessionRpc("Editor.cs");
        runtime.Connections.AddOrUpdate("vs-1", rpc);
        var response = await runtime.Tools.TracepointRemove(name: name, groupName: group,
            filePath: "C:/traces/dump.jsonl", session: "NetVsMcp");
        Assert.True(response.Success);
        Assert.Equal(new TracepointRemoveRequest(name, group, "C:/traces/dump.jsonl"), rpc.LastTracepointRemoveRequest);
        Assert.Equal(2, response.Value!.Removed);
    }

    [Theory]
    [InlineData(null, null, null)]
    [InlineData("a", "group", null)]
    [InlineData(" ", null, null)]
    [InlineData("a", null, " ")]
    public async Task RemoveRejectsInvalidScopeBeforeDispatch(string? name, string? group, string? path)
    {
        var runtime = CreateRuntime();
        Assert.False((await runtime.Tools.TracepointRemove(name, group, path)).Success);
    }

    [Fact]
    public async Task TracepointCreationRoutesBySolutionAndForwardsFileOutput()
    {
        var runtime = CreateRuntime();
        runtime.Sessions.Register(CreateRegistration("vs-1", "NetVsMcp"));
        var rpc = new FakeVisualStudioSessionRpc("Editor.cs");
        runtime.Connections.AddOrUpdate("vs-1", rpc);
        var result = await runtime.Tools.TracepointSet("Editor.cs", 10, "value={value}",
            filePath: "C:/traces/pricing.jsonl", groupName: "pricing", session: "NetVsMcp");
        Assert.True(result.Success);
        Assert.Equal("C:/traces/pricing.jsonl", rpc.LastBreakpointSetRequest!.TracepointFilePath);
        Assert.True(rpc.LastBreakpointSetRequest.ContinueAfterAction);
        Assert.Equal("value={value}", rpc.LastBreakpointSetRequest.ActionMessage);
        Assert.False((await runtime.Tools.TracepointSet("Editor.cs", 10, " ")).Success);
    }

    [Fact]
    public async Task TracepointResultsSupportSessionGroupAndLocationWithoutPointIds()
    {
        var runtime = CreateRuntime();
        runtime.Sessions.Register(CreateRegistration("vs-1", "NetVsMcp"));
        var rpc = new FakeVisualStudioSessionRpc("Editor.cs");
        runtime.Connections.AddOrUpdate("vs-1", rpc);
        Assert.True((await runtime.Tools.TracepointResults(session: "vs-1")).Success);
        Assert.Equal(new TracepointResultsRequest(), rpc.LastTracepointRequest);
        await runtime.Tools.TracepointResults(groupName: "pricing", session: "vs-1");
        Assert.Equal("pricing", rpc.LastTracepointRequest!.GroupName);
        await runtime.Tools.TracepointResults(documentPath: "Order.cs", line: 10, session: "vs-1");
        Assert.Equal("Order.cs", rpc.LastTracepointRequest!.DocumentPath);
        Assert.Equal(10, rpc.LastTracepointRequest.Line);
        await runtime.Tools.TracepointResultsClear(groupName: "pricing", session: "vs-1");
        Assert.Equal("pricing", rpc.LastTracepointResultsClearRequest!.GroupName);
        await runtime.Tools.TracepointResultsClear(documentPath: "Order.cs", line: 10, session: "vs-1");
        Assert.Equal(10, rpc.LastTracepointResultsClearRequest!.Line);
    }


    [Fact]
    public async Task TracepointScopesRejectConflictingOrIncompleteSelectors()
    {
        var tools = CreateRuntime().Tools;
        Assert.False((await tools.TracepointResults("a", groupName: "pricing")).Success);
        Assert.False((await tools.TracepointResults(line: 10)).Success);
        Assert.False((await tools.TracepointResults(documentPath: "Order.cs", line: 0)).Success);
        Assert.False((await tools.TracepointResultsClear(all: true, groupName: "pricing")).Success);
        Assert.False((await tools.TracepointResultsClear(groupName: "pricing", documentPath: "Order.cs")).Success);
    }


    [Theory]
    [InlineData("exact breakpoint name", false)]
    [InlineData(null, true)]
    public async Task TracepointResultsClearRoutesExplicitScope(string? name, bool all)
    {
        var runtime = CreateRuntime();
        runtime.Sessions.Register(CreateRegistration("vs-1", "NetVsMcp"));
        var rpc = new FakeVisualStudioSessionRpc("Editor.cs");
        runtime.Connections.AddOrUpdate("vs-1", rpc);
        var response = await runtime.Tools.TracepointResultsClear(name, all, session: "vs-1");
        Assert.True(response.Success);
        Assert.Equal(new TracepointResultsClearRequest(name, all), rpc.LastTracepointResultsClearRequest);
        Assert.Equal(new TracepointResultsClearResult(2, 3, 42), response.Value);
    }


    [Theory]
    [InlineData(null, false)]
    [InlineData("", false)]
    [InlineData(" ", false)]
    [InlineData("a", true)]
    [InlineData("", true)]
    public async Task TracepointResultsClearRejectsMissingOrConflictingScope(string? name, bool all)
    {
        var response = await CreateRuntime().Tools.TracepointResultsClear(name, all);
        Assert.False(response.Success);
    }


    [Fact]
    public async Task TracepointResultsRouteExactNameAndCursor()
    {
        var runtime = CreateRuntime();
        runtime.Sessions.Register(CreateRegistration("vs-1", "NetVsMcp"));
        var rpc = new FakeVisualStudioSessionRpc("Editor.cs");
        runtime.Connections.AddOrUpdate("vs-1", rpc);
        var response = await runtime.Tools.TracepointResults("exact breakpoint name", 42, 7, session: "vs-1");
        Assert.True(response.Success);
        Assert.Equal(new TracepointResultsRequest("exact breakpoint name", 42, 7), rpc.LastTracepointRequest);
        Assert.Equal("notCollected", response.Value!.CollectionStatus);
    }


    [Theory]
    [InlineData("", 0, 100)]
    [InlineData("a", -1, 100)]
    [InlineData("a", 0, 0)]
    [InlineData("a", 0, 501)]
    public async Task TracepointResultsRejectInvalidInputsBeforeRouting(string name, long after, int max)
    {
        var response = await CreateRuntime().Tools.TracepointResults(name, after, max);
        Assert.False(response.Success);
    }

}
