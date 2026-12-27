using System.Text.Encodings.Web;
using System.Text.Json;

namespace NetVsMcp.E2E.Infrastructure.Checks;

/// <summary>
/// Reading helpers for the parsed values <see cref="JsonValue"/> produces, and JSON output for evidence files.
/// </summary>
internal static class Json
{
    private static readonly JsonSerializerOptions Compact =
        new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private static readonly JsonSerializerOptions Indented = new(Compact) { WriteIndented = true };

    public static string Write(
        object? value,
        bool indented = false) => JsonSerializer.Serialize(value, indented ? Indented : Compact);

    /// <summary>An anonymous object, or any other serializable value, as a parsed JSON value.</summary>
    public static object? From(object? value) => JsonValue.TryParse(Write(value), out var parsed) ? parsed : null;

    public static Dictionary<string, object?> Arguments(object? value) =>
        From(value) as Dictionary<string, object?> ?? [];

    public static object? ReadFile(string path) => JsonValue.TryParse(SharedFile.ReadAllText(path), out var parsed)
        ? parsed
        : throw new InvalidDataException($"{path} is not valid JSON.");

    public static object? Get(
        this object? value,
        string key) => (value as Dictionary<string, object?>)?.GetValueOrDefault(key);

    public static string? GetString(this object? value, string key) => value.Get(key) as string;

    public static long? GetInteger(this object? value, string key) => value.Get(key) as long?;

    /// <summary>A text that has to be there: without it the next call would silently lose an argument.</summary>
    public static string RequiredText(this object? value, string key) =>
        value.GetString(key) ?? throw new StepFailedException($"The reply has no text '{key}'.");

    /// <summary>A number that has to be there: without it the next call would silently lose an argument.</summary>
    public static long RequiredNumber(this object? value, string key) =>
        value.GetInteger(key) ?? throw new StepFailedException($"The reply has no number '{key}'.");

    public static bool IsTrue(this object? value, string key) => value.Get(key) is true;

    public static List<object?> Items(this object? value) => value as List<object?> ?? [];

    public static List<object?> Items(this object? value, string key) => value.Get(key).Items();

    /// <summary>The first non-null value stored under a key anywhere in the value, parents before children.</summary>
    public static object? Find(this object? value, string key)
    {
        if (value is Dictionary<string, object?> map)
        {
            if (map.TryGetValue(key, out var direct))
            {
                return direct;
            }

            return map.Values.Select(child => child.Find(key)).FirstOrDefault(found => found is not null);
        }

        return value is List<object?> list
            ? list.Select(child => child.Find(key)).FirstOrDefault(found => found is not null)
            : null;
    }

    /// <summary>A tool reply without its <c>value</c> wrapper.</summary>
    public static object? Unwrap(this object? value) =>
        value is Dictionary<string, object?> map && map.TryGetValue("value", out var inner) ? inner : value;
}
