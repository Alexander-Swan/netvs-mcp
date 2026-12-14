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

}
