using System.Text.Json;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Broker.Tests.Hosting;

public class ToolSchemaCompactorTests
{
    [Fact]
    public void NullDefault_IsDroppedWithItsNullType()
    {
        AssertCompacted(
            """{"type":"object","properties":{"path":{"description":"A path.","type":["string","null"],"default":null}}}""",
            """{"type":"object","properties":{"path":{"description":"A path.","type":"string"}}}""");
    }

    [Fact]
    public void NullEnumValue_IsDroppedWithTheNullDefault()
    {
        AssertCompacted(
            """{"type":"object","properties":{"action":{"type":["string","null"],"enum":["Break","Continue",null],"default":null}}}""",
            """{"type":"object","properties":{"action":{"type":"string","enum":["Break","Continue"]}}}""");
    }

    [Fact]
    public void SeveralRemainingTypes_StayAList()
    {
        AssertCompacted(
            """{"type":"object","properties":{"value":{"type":["string","integer","null"],"default":null}}}""",
            """{"type":"object","properties":{"value":{"type":["string","integer"]}}}""");
    }

    [Theory]
    [InlineData("""{"type":"object","properties":{"line":{"type":"integer"}},"required":["line"]}""")]
    [InlineData("""{"type":"object","properties":{"column":{"type":["integer","null"],"default":1}}}""")]
    [InlineData("""{"type":"object","properties":{"save":{"type":"boolean","default":false}}}""")]
    [InlineData("""{"type":"object","properties":{"text":{"type":["string","null"]}},"required":["text"]}""")]
    [InlineData("""{"type":"object"}""")]
    public void OtherSchemas_StayAsTheyAre(string schema) => AssertCompacted(schema, schema);

    [Fact]
    public void ArrayItemsAndNestedOptions_KeepTheirTypes()
    {
        AssertCompacted(
            """{"type":"object","properties":{"include":{"type":["array","null"],"items":{"type":["string","null"]},"default":null}}}""",
            """{"type":"object","properties":{"include":{"type":"array","items":{"type":["string","null"]}}}}""");
    }

    private static void AssertCompacted(string schema, string expected) =>
        Assert.Equal(expected, ToolSchemaCompactor.Compact(JsonDocument.Parse(schema).RootElement).GetRawText());
}
