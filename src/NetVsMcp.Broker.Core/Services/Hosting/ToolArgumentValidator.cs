using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Protocol;

namespace NetVsMcp.Broker.Services;

/// <summary>
/// Checks call arguments against the tool's input schema before invocation. The MCP SDK reports argument
/// binding failures (a missing required parameter, a string where an integer array is expected) only as
/// "An error occurred invoking 'tool'", which gives the caller nothing to correct.
/// </summary>
internal static class ToolArgumentValidator
{
    public static CallToolResult? Validate(RequestContext<CallToolRequestParams> request)
    {
        if (request.Params is not { } parameters) return null;
        var tool = request.MatchedPrimitive as McpServerTool;
        if (tool is null && request.Server?.ServerOptions.ToolCollection is { } tools)
            tools.TryGetPrimitive(parameters.Name, out tool);
        if (tool is null) return null;
        var message = Validate(tool.ProtocolTool.InputSchema, parameters.Arguments, out var missing);
        return message is null ? null : Failure(message, missing is null
            ? "Check the tool schema and retry with valid arguments."
            : $"Retry the tool call with the required `{missing}` parameter.");
    }

    public static string? Validate(JsonElement schema, IDictionary<string, JsonElement>? arguments) =>
        Validate(schema, arguments, out _);

    public static string? Validate(JsonElement schema, IDictionary<string, JsonElement>? arguments, out string? missingParameter)
    {
        missingParameter = null;
        if (schema.ValueKind != JsonValueKind.Object ||
            !schema.TryGetProperty("properties", out var properties) || properties.ValueKind != JsonValueKind.Object)
            return null;

        if (schema.TryGetProperty("required", out var required) && required.ValueKind == JsonValueKind.Array)
        {
            foreach (var name in required.EnumerateArray().Select(item => item.GetString()).OfType<string>())
            {
                if (arguments is null || !arguments.TryGetValue(name, out var value) || value.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
                {
                    missingParameter = name;
                    return $"Mandatory parameter '{name}' was not provided by the agent.";
                }
            }
        }

        if (arguments is null) return null;
        foreach (var argument in arguments)
        {
            if (!properties.TryGetProperty(argument.Key, out var property)) continue;
            // Required nulls were refused above, so a parameter without a default is optional and defaults to null.
            if (argument.Value.ValueKind == JsonValueKind.Null && !property.TryGetProperty("default", out _)) continue;
            var problem = Mismatch(property, argument.Value);
            if (problem is not null) return $"Parameter `{argument.Key}` {problem}";
        }

        return null;
    }

    private static string? Mismatch(JsonElement schema, JsonElement value)
    {
        var types = Types(schema);
        if (types.Count == 0 || types.Any(type => Matches(type, value)))
        {
            if (value.ValueKind == JsonValueKind.Array && schema.TryGetProperty("items", out var items))
            {
                var index = 0;
                foreach (var item in value.EnumerateArray())
                {
                    var itemProblem = Mismatch(items, item);
                    if (itemProblem is not null) return $"item {index} {itemProblem}";
                    index++;
                }
            }

            return null;
        }

        return $"must be {string.Join(" or ", types)}, not {Describe(value)}.";
    }

    private static List<string> Types(JsonElement schema)
    {
        if (!schema.TryGetProperty("type", out var type)) return [];
        return type.ValueKind switch
        {
            JsonValueKind.String => [type.GetString()!],
            JsonValueKind.Array => type.EnumerateArray().Select(item => item.GetString()).OfType<string>().ToList(),
            _ => []
        };
    }

    private static bool Matches(string type, JsonElement value) => type switch
    {
        "string" => value.ValueKind == JsonValueKind.String,
        "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _) || IsIntegerText(value),
        "number" => value.ValueKind == JsonValueKind.Number || IsNumberText(value),
        "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
        "array" => value.ValueKind == JsonValueKind.Array,
        "object" => value.ValueKind == JsonValueKind.Object,
        "null" => value.ValueKind == JsonValueKind.Null,
        _ => true
    };

    // The SDK also binds a number sent as text ("5"), so it must not be refused here.
    private static bool IsIntegerText(JsonElement value) =>
        value.ValueKind == JsonValueKind.String &&
        long.TryParse(value.GetString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _);

    // The last character excludes "NaN" and "Infinity", which the SDK does not bind.
    private static bool IsNumberText(JsonElement value) =>
        value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 } text && char.IsDigit(text[text.Length - 1]) &&
        double.TryParse(text, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
            CultureInfo.InvariantCulture, out _);

    private static string Describe(JsonElement value) => value.ValueKind switch
    {
        JsonValueKind.String => $"the string \"{Truncate(value.GetString())}\"",
        JsonValueKind.Number => $"the number {value.GetRawText()}",
        JsonValueKind.True or JsonValueKind.False => "a boolean",
        JsonValueKind.Array => "an array",
        JsonValueKind.Object => "an object",
        _ => "null"
    };

    private static string Truncate(string? text) => text is null ? "" : text.Length <= 40 ? text : text.Substring(0, 40) + "...";

    private static CallToolResult Failure(string message, string nextActions)
    {
        var envelope = new JsonObject
        {
            ["success"] = false,
            ["message"] = message,
            ["metadata"] = new JsonObject
            {
                ["error_code"] = ToolErrorCodes.InvalidRequest,
                ["nextActions"] = nextActions
            }
        };
        return new CallToolResult
        {
            IsError = true,
            Content = [new TextContentBlock { Text = envelope.ToJsonString() }]
        };
    }
}
