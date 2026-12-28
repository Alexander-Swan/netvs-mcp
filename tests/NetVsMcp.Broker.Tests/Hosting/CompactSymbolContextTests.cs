using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using NetVsMcp.Broker.Services;
using Xunit;

namespace NetVsMcp.Broker.Tests.Hosting;

public class CompactSymbolContextTests
{
    [Fact]
    public void SymbolContext_KeepsTheSymbolKind()
    {
        const string envelope = """
            {"success":true,"value":{
              "document":{"document":{"name":"Program.cs","path":"C:\\src\\App\\Program.cs"},"text":"x","source":"live","usedLiveBuffer":true},
              "definition":{"symbol":{"name":"App.Program.Double","kind":"Method","file":"C:\\src\\App\\Program.cs","line":53,"column":49},
                            "definitions":[{"location":"C:\\src\\App\\Program.cs:53:49"}],"navigated":false},
              "references":{"symbol":{"name":"App.Program.Double","kind":"Method"},"references":[]},
              "snippet":"53: public static int Double(int value)"}}
            """;
        var result = new CallToolResult
        {
            Content = [new TextContentBlock { Text = envelope }],
            StructuredContent = JsonDocument.Parse(envelope).RootElement.Clone()
        };

        new CompactMcpResponseFormatter().Apply(result, "symbol_context", @"C:\src\App.slnx");

        var output = JsonNode.Parse(Assert.IsType<TextContentBlock>(Assert.Single(result.Content)).Text)!.AsObject();
        Assert.Equal("Method", output["kind"]!.GetValue<string>());
        Assert.Equal("App.Program.Double", output["symbol"]!.GetValue<string>());
        Assert.Contains("Double", output["snippet"]!.GetValue<string>());
    }
}
