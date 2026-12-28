using ModelContextProtocol.Protocol;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Broker.Tests.Hosting;

public class ToolFailureMarkerTests
{
    private static CallToolResult Result(string text) => new() { Content = [new TextContentBlock { Text = text }] };

    [Fact]
    public void FailedEnvelope_SetsIsError()
    {
        var result = Result("""{"success":false,"message":"No session matched 'vs-0'.","metadata":{"error_code":"session_routing_failed"}}""");

        ToolFailureMarker.Apply(result);

        Assert.True(result.IsError);
    }

    [Theory]
    [InlineData("""{"success":true,"value":{"supported":true,"success":false,"text":"no element"}}""")]
    [InlineData("""{"success":true,"value":{"supported":false,"success":false}}""")]
    public void FailedOperation_SetsIsError(string text)
    {
        var result = Result(text);

        ToolFailureMarker.Apply(result);

        Assert.True(result.IsError);
    }

    [Theory]
    [InlineData("""{"success":false,"message":"failed"}""", true)]
    [InlineData("""{"success":true,"value":{"supported":false}}""", true)]
    [InlineData("""{"success":true,"value":{"success":false}}""", true)]
    [InlineData("""{"success":true,"value":{"supported":true,"success":true}}""", false)]
    [InlineData("""{"success":true,"value":"text"}""", false)]
    public void StructuredContent_DecidesWithoutText(string structured, bool failed)
    {
        var result = new CallToolResult
        {
            Content = [new TextContentBlock { Text = "summary text" }],
            StructuredContent = System.Text.Json.JsonDocument.Parse(structured).RootElement.Clone()
        };

        ToolFailureMarker.Apply(result);

        Assert.Equal(failed, result.IsError == true);
    }

    [Fact]
    public void AnExistingErrorFlagIsKept()
    {
        var result = Result("""{"success":true}""");
        result.IsError = true;

        ToolFailureMarker.Apply(result);

        Assert.True(result.IsError);
    }

    [Theory]
    [InlineData("""{"success":true,"value":{"name":"QaFull"}}""")]
    [InlineData("""[{"sessionId":"vs-1"}]""")]
    [InlineData("\"vs-1\"")]
    [InlineData("true")]
    [InlineData("not json")]
    [InlineData("""{"success":true,"value":{"supported":true,"success":true,"text":"marked"}}""")]
    public void SuccessfulOrUnwrappedResults_StayUnflagged(string text)
    {
        var result = Result(text);

        ToolFailureMarker.Apply(result);

        Assert.NotEqual(true, result.IsError);
    }
}
