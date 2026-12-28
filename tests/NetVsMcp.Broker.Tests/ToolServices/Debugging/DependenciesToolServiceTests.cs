using NetVsMcp.Contracts.Debugging;

namespace NetVsMcp.Broker.Tests.ToolServices.Debugging;

public sealed class DependenciesToolServiceTests : BrokerToolServiceTestBase
{
    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(null, true)]
    public async Task BreakpointDependency_WarnsUnlessExtensionConfirmsEnforcement(bool? enforced, bool warning)
    {
        var runtime = CreateRuntime();
        var session = new FakeVisualStudioSessionRpc("Program.cs") { BreakpointDependencyEnforced = enforced };
        runtime.Sessions.Register(CreateRegistration("vs-1", "NetVsMcp"));
        runtime.Connections.AddOrUpdate("vs-1", session);

        var response = await runtime.Tools.BreakpointSet("Program.cs", 42, dependsOnBreakpointName: "prerequisite", sessionId: "vs-1");

        Assert.True(response.Success);
        Assert.Equal(enforced, response.Value!.DependencyEnforced);
        if (warning) Assert.Contains("did not confirm enforcement", response.Message);
        else Assert.Null(response.Message);
    }

    [Fact]
    public async Task BreakpointDependency_ReturnsExtensionReadFailureReason()
    {
        const string reason = "This Visual Studio instance does not expose native breakpoint dependencies. Cause: TypeLoadException: IBreakpoint170";
        var runtime = CreateRuntime();
        var session = new FakeVisualStudioSessionRpc("Program.cs") { BreakpointDependencyEnforced = false, BreakpointDependencyError = reason };
        runtime.Sessions.Register(CreateRegistration("vs-1", "NetVsMcp"));
        runtime.Connections.AddOrUpdate("vs-1", session);

        var response = await runtime.Tools.BreakpointSet("Program.cs", 42, dependsOnBreakpointName: "prerequisite", sessionId: "vs-1");

        Assert.True(response.Success);
        Assert.Equal(reason, response.Value!.DependencyError);
        Assert.Contains("did not confirm enforcement", response.Message);
    }

    [Fact]
    public void BreakpointInfo_DependencyErrorRoundTripsThroughJson()
    {
        var json = """{"name":"B","line":3,"column":1,"enabled":true,"dependsOnBreakpointName":"A","dependencyEnforced":false,"dependencyError":"label mismatch"}""";
        var info = System.Text.Json.JsonSerializer.Deserialize<BreakpointInfo>(json, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;

        Assert.Equal("label mismatch", info.DependencyError);
        Assert.Contains("\"dependencyError\":\"label mismatch\"",
            System.Text.Json.JsonSerializer.Serialize(info, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web)));
    }
}
