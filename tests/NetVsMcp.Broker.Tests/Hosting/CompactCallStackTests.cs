using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using NetVsMcp.Broker.Services;
using Xunit;

namespace NetVsMcp.Broker.Tests.Hosting;

public class CompactCallStackTests
{
    [Theory]
    [InlineData("debug_get_callstack")]
    [InlineData("thread_get_callstack")]
    public void AwaitingMethods_AreShownLikeFramesWithoutAnIndex(string tool)
    {
        var output = Format(tool, """
            "awaitedBy":[{"functionName":"App.Program.Main","file":"C:\\src\\App\\Program.cs","line":9,"column":5}]
            """);

        var awaiting = Assert.Single(output["awaitedBy"]!.AsArray())!.AsObject();
        Assert.Equal("App.Program.Main", awaiting["function"]!.GetValue<string>());
        Assert.EndsWith("Program.cs:9:5", awaiting["location"]!.GetValue<string>());
        Assert.False(awaiting.ContainsKey("index"));
    }

    [Theory]
    [InlineData("debug_get_callstack")]
    [InlineData("thread_get_callstack")]
    public void WithoutAwaitingMethods_TheListIsLeftOut(string tool) =>
        Assert.False(Format(tool, "\"awaitedBy\":null").ContainsKey("awaitedBy"));

    private static JsonObject Format(string tool, string awaitedBy)
    {
        var envelope = """
            {"success":true,"value":{"state":{"mode":"dbgBreakMode"},"supported":true,
              "thread":{"id":4,"name":"Worker","isCurrent":true},
              "frames":[{"functionName":"App.Program.Add","file":"C:\\src\\App\\Program.cs","line":20,"column":9,"frameIndex":1}],
            """ + awaitedBy + "}}";
        var result = new CallToolResult
        {
            Content = [new TextContentBlock { Text = envelope }],
            StructuredContent = JsonDocument.Parse(envelope).RootElement.Clone()
        };

        new CompactMcpResponseFormatter().Apply(result, tool, @"C:\src\App.slnx");

        return JsonNode.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text)!.AsObject();
    }
}
