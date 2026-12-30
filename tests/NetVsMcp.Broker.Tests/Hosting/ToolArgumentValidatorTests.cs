using System.Text.Json;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Broker.Tests.Hosting;

public class ToolArgumentValidatorTests
{
    private static readonly JsonElement Schema = JsonDocument.Parse("""
        {
          "type": "object",
          "properties": {
            "expectedStopId": { "type": "string" },
            "expectedGeneration": { "type": "integer" },
            "memberPath": { "type": "array", "items": { "type": "integer" } },
            "includeContext": { "type": "boolean" },
            "ratio": { "type": "number" },
            "sessionId": { "type": "string" },
            "maxItems": { "type": "integer", "default": 100 }
          },
          "required": ["expectedStopId", "expectedGeneration"]
        }
        """).RootElement;

    private static Dictionary<string, JsonElement> Args(string json) =>
        JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;

    [Fact]
    public void ValidArguments_Pass()
    {
        Assert.Null(ToolArgumentValidator.Validate(Schema,
            Args("""{"expectedStopId":"a:1:1","expectedGeneration":1,"memberPath":[2,0],"sessionId":null,"extra":"ignored"}""")));
    }

    [Fact]
    public void MissingRequiredParameter_IsNamed()
    {
        var message = ToolArgumentValidator.Validate(Schema, Args("""{"expectedGeneration":1}"""), out var missing);

        Assert.Equal("Mandatory parameter 'expectedStopId' was not provided by the agent.", message);
        Assert.Equal("expectedStopId", missing);
    }

    [Fact]
    public void NullRequiredParameter_IsMissing()
    {
        Assert.Equal("Mandatory parameter 'expectedGeneration' was not provided by the agent.",
            ToolArgumentValidator.Validate(Schema, Args("""{"expectedStopId":"a","expectedGeneration":null}""")));
    }

    [Theory]
    [InlineData("memberPath")]
    [InlineData("sessionId")]
    public void NullOptionalParameter_PassesAsIfLeftOut(string parameter)
    {
        var arguments = Args("""{"expectedStopId":"a","expectedGeneration":1}""");
        arguments[parameter] = JsonSerializer.SerializeToElement<string?>(null);

        Assert.Null(ToolArgumentValidator.Validate(Schema, arguments));
    }

    [Fact]
    public void NullForAParameterWithAnotherDefault_IsRejected()
    {
        Assert.Equal("Parameter `maxItems` must be integer, not null.",
            ToolArgumentValidator.Validate(Schema, Args("""{"expectedStopId":"a","expectedGeneration":1,"maxItems":null}""")));
    }

    [Fact]
    public void WrongArrayItemType_ExplainsTheExpectedType()
    {
        Assert.Equal("Parameter `memberPath` item 0 must be integer, not the string \"Items\".",
            ToolArgumentValidator.Validate(Schema, Args("""{"expectedStopId":"a","expectedGeneration":1,"memberPath":["Items"]}""")));
    }

    [Theory]
    [InlineData("""{"expectedStopId":"a","expectedGeneration":"5"}""")]
    [InlineData("""{"expectedStopId":"a","expectedGeneration":"-5","memberPath":["1","0"]}""")]
    [InlineData("""{"expectedStopId":"a","expectedGeneration":1,"ratio":"0.5"}""")]
    public void NumberSentAsText_Passes(string arguments)
    {
        Assert.Null(ToolArgumentValidator.Validate(Schema, Args(arguments)));
    }

    [Theory]
    [InlineData("expectedGeneration", "integer", "1.5")]
    [InlineData("expectedGeneration", "integer", " 5")]
    [InlineData("expectedGeneration", "integer", "")]
    [InlineData("ratio", "number", "NaN")]
    [InlineData("ratio", "number", "1,5")]
    public void TextThatIsNotANumber_IsRejected(string parameter, string type, string text)
    {
        var arguments = Args("""{"expectedStopId":"a","expectedGeneration":1}""");
        arguments[parameter] = JsonSerializer.SerializeToElement(text);

        Assert.Equal($"Parameter `{parameter}` must be {type}, not the string \"{text}\".",
            ToolArgumentValidator.Validate(Schema, arguments));
    }

    [Fact]
    public void FractionalNumberForInteger_IsRejected()
    {
        Assert.Equal("Parameter `expectedGeneration` must be integer, not the number 1.5.",
            ToolArgumentValidator.Validate(Schema, Args("""{"expectedStopId":"a","expectedGeneration":1.5}""")));
    }

    [Fact]
    public void WrongScalarType_IsRejected()
    {
        Assert.Equal("Parameter `includeContext` must be boolean, not the string \"yes\".",
            ToolArgumentValidator.Validate(Schema, Args("""{"expectedStopId":"a","expectedGeneration":1,"includeContext":"yes"}""")));
    }

    [Fact]
    public void SchemaWithoutProperties_IsNotValidated()
    {
        Assert.Null(ToolArgumentValidator.Validate(JsonDocument.Parse("{}").RootElement, Args("{}")));
    }
}
