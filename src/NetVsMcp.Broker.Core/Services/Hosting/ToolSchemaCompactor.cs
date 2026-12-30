using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Server;

namespace NetVsMcp.Broker.Services;

/// <summary>
/// Shortens the input schemas that clients receive. The MCP SDK publishes `string? path = null` as
/// `"type": ["string", "null"], "default": null`. A parameter missing from `required` is optional anyway, so both
/// nulls only cost tokens. <see cref="ToolArgumentValidator"/> still accepts an explicit null for these parameters.
/// </summary>
internal static class ToolSchemaCompactor
{
    /// <summary>Changes the tools themselves, so call it once, before they are served.</summary>
    public static void Apply(IEnumerable<McpServerTool> tools)
    {
        foreach (var tool in tools)
            tool.ProtocolTool.InputSchema = Compact(tool.ProtocolTool.InputSchema);
    }

    public static JsonElement Compact(JsonElement schema)
    {
        if (JsonObject.Create(schema) is not { } root || root["properties"] is not JsonObject properties) return schema;

        var changed = false;
        foreach (var property in properties.Select(pair => pair.Value).OfType<JsonObject>())
        {
            if (!property.TryGetPropertyValue("default", out var defaultValue) || defaultValue is not null) continue;

            property.Remove("default");
            DropNullType(property);
            DropNullEnumValue(property);
            changed = true;
        }

        return changed ? JsonSerializer.SerializeToElement(root) : schema;
    }

    private static void DropNullType(JsonObject property)
    {
        if (property["type"] is not JsonArray types) return;

        var remaining = types.Select(type => type!.GetValue<string>()).Where(type => type != "null").ToArray();
        property["type"] = remaining.Length == 1
            ? JsonValue.Create(remaining[0])
            : new JsonArray(remaining.Select(type => (JsonNode?)JsonValue.Create(type)).ToArray());
    }

    private static void DropNullEnumValue(JsonObject property)
    {
        if (property["enum"] is not JsonArray values) return;

        for (var index = values.Count - 1; index >= 0; index--)
            if (values[index] is null) values.RemoveAt(index);
    }
}
