using System.Text.Json;
using System.Text.Json.Nodes;
using ModelContextProtocol.Protocol;

namespace NetVsMcp.Broker.Services;

/// <summary>
/// Sets <see cref="CallToolResult.IsError"/> for a tool result whose envelope reports <c>success: false</c>,
/// or whose operation value reports <c>supported: false</c> or <c>success: false</c> (the compact formatter's rule).
/// Compact tools are flagged by their formatter; this covers every other tool, so a failed call
/// (an unknown route, a rejected argument, an unknown guide) is never reported as a success.
/// </summary>
internal static class ToolFailureMarker
{
    public static void Apply(CallToolResult result)
    {
        if (result.IsError == true) return;
        if (result.StructuredContent is { ValueKind: JsonValueKind.Object } structured && IsFailure(structured))
        {
            result.IsError = true;
            return;
        }
        foreach (var text in result.Content.OfType<TextContentBlock>())
        {
            try
            {
                if (JsonNode.Parse(text.Text) is JsonObject envelope && (IsFalse(envelope["success"]) ||
                    envelope["value"] is JsonObject operation && (IsFalse(operation["supported"]) || IsFalse(operation["success"]))))
                {
                    result.IsError = true;
                    return;
                }
            }
            catch (JsonException) { }
        }
    }

    private static bool IsFailure(JsonElement envelope) =>
        IsFalse(envelope, "success") || envelope.TryGetProperty("value", out var operation) &&
        operation.ValueKind == JsonValueKind.Object && (IsFalse(operation, "supported") || IsFalse(operation, "success"));

    private static bool IsFalse(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.False;

    private static bool IsFalse(JsonNode? node) =>
        node is JsonValue value && value.TryGetValue<bool>(out var flag) && !flag;
}
