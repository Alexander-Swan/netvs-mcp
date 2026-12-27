using System.Globalization;
using System.Text;
using System.Text.Json;

namespace NetVsMcp.E2E.Infrastructure.Checks;

/// <summary>Plain JSON values: null, bool, long, double, string, List, Dictionary (insertion order kept).</summary>
internal static class JsonValue
{
    public static bool TryParse(string text, out object? value)
    {
        try
        {
            using var document = JsonDocument.Parse(text, new JsonDocumentOptions { MaxDepth = 512 });
            value = Convert(document.RootElement);

            return true;
        }
        catch (JsonException)
        {
            value = null;

            return false;
        }
    }

    /// <summary>The parsed value, or the text itself when it is not JSON.</summary>
    public static object? ParseOrText(string text) => TryParse(text, out var value) ? value : text;

    /// <summary>A string as it is; any other value as compact JSON without escaping non-ASCII characters.</summary>
    public static string Text(object? value)
    {
        if (value is string text)
        {
            return text;
        }

        var builder = new StringBuilder();
        Write(builder, value);

        return builder.ToString();
    }

    public static bool AreEqual(object? left, object? right) => (left, right) switch
    {
        (null, null) => true,
        (bool value, bool otherValue) => value == otherValue,
        (long number, long otherNumber) => number == otherNumber,
        (long or double, long or double) => ToDouble(left) == ToDouble(right),
        (string text, string otherText) => string.Equals(text, otherText, StringComparison.Ordinal),
        (List<object?> items, List<object?> otherItems) => items.Count == otherItems.Count
            && items.Zip(otherItems).All(pair => AreEqual(pair.First, pair.Second)),
        (Dictionary<string, object?> action, Dictionary<string, object?> button) =>
            action.Count == button.Count
                && action.All(pair => button.TryGetValue(pair.Key, out var other) && AreEqual(pair.Value, other)),
        _ => false,
    };

    public static double ToDouble(object? value) => value is long number ? number : (double)value!;

    private static object? Convert(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => ConvertObject(element),
        JsonValueKind.Array => element.EnumerateArray().Select(Convert).ToList(),
        JsonValueKind.String => element.GetString(),
        JsonValueKind.Number => element.GetRawText().AsSpan().ContainsAny('.', 'e', 'E')
            || !element.TryGetInt64(out var number)
            ? (object)element.GetDouble()
            : number,
        JsonValueKind.True => true,
        JsonValueKind.False => false,
        _ => null,
    };

    private static Dictionary<string, object?> ConvertObject(JsonElement element)
    {
        var result = new Dictionary<string, object?>(StringComparer.Ordinal);

        foreach (var property in element.EnumerateObject())
        {
            result[property.Name] = Convert(property.Value);
        }

        return result;
    }

    private static void Write(StringBuilder builder, object? value)
    {
        switch (value)
        {
            case null: builder.Append("null"); break;
            case bool flag: builder.Append(flag ? "true" : "false"); break;
            case long number: builder.Append(number.ToString(CultureInfo.InvariantCulture)); break;
            case double number: builder.Append(Number(number)); break;
            case string text: WriteString(builder, text); break;
            case List<object?> list:
                builder.Append('[');

                for (var i = 0; i < list.Count; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    Write(builder, list[i]);
                }

                builder.Append(']');
                break;
            case Dictionary<string, object?> map:
                builder.Append('{');
                var first = true;

                foreach (var (key, item) in map)
                {
                    if (!first)
                    {
                        builder.Append(',');
                    }

                    first = false;
                    WriteString(builder, key);
                    builder.Append(':');
                    Write(builder, item);
                }

                builder.Append('}');
                break;
            default: throw new ArgumentException($"Not a JSON value: {value.GetType()}", nameof(value));
        }
    }

    public static string Number(double value)
    {
        var text = value.ToString("R", CultureInfo.InvariantCulture);

        return text.AsSpan().ContainsAny('.', 'E') || !double.IsFinite(value) ? text : text + ".0";
    }

    private static void WriteString(StringBuilder builder, string text)
    {
        builder.Append('"');

        foreach (var character in text)
        {
            switch (character)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                case '\b': builder.Append("\\b"); break;
                case '\f': builder.Append("\\f"); break;
                default:
                    if (character < 0x20)
                    {
                        builder.Append("\\u").Append(((int)character).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(character);
                    }

                    break;
            }
        }

        builder.Append('"');
    }
}
