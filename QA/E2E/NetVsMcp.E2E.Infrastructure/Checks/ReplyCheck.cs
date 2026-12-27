using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace NetVsMcp.E2E.Infrastructure.Checks;

/// <summary>
/// Assertions on one tool reply. Each is a short expression; all must hold.
/// <code>
/// ok | err | err:code      the call succeeded / failed / failed with that error code
/// path op value            compare a value of the reply
/// </code>
/// Paths: <c>$</c> parsed reply, <c>$text</c> raw text, <c>a.b[0]["k.x"]</c>, <c>..k</c> first key k anywhere,
/// <c>*</c> any element, <c>all*</c> every element, <c>[?k=v]</c> first match, <c>[??k=v]</c> all matches,
/// <c>#path</c> length (an absent value has none, so <c>#path == 0</c> fails for it),
/// <c>@nsha:path</c> SHA-256 with normalized newlines.
/// Operators: == != >= &lt;= > &lt; ~ (contains) !~ =~ (regex) in notin has exists !exists.
/// </summary>
internal static partial class ReplyCheck
{
    private static readonly object Missing = new();

    [GeneratedRegex(
        """^((?:\[\?[^\]]*\]|\["(?:[^"\\]|\\.)*"\]|\S)+)"""
        + """\s+(==|!=|>=|<=|=~|!~|~|>|<|notin|in|has|!exists|exists)(?:\s+(.*))?$""",
        RegexOptions.Singleline)]
    private static partial Regex Expression();

    [GeneratedRegex("""\[\?[^\]]*\]|\["(?:[^"\\]|\\.)*"\]|\.\.[^.\[\]]+|\[-?\d+\]|all\*|\*|[^.\[\]]+""")]
    private static partial Regex PathToken();

    [GeneratedRegex(@"\A(-?\d+)\s*([+-])\s*(\d+)\z")]
    private static partial Regex Arithmetic();

    [GeneratedRegex(@"(?<=(?<!\\)(?:\\\\)*)\\u([0-9A-Fa-f]{4})")]
    private static partial Regex EscapedLetter();

    public static string NormalizedSha256(string text) => System.Convert.ToHexStringLower(
        SHA256.HashData(Encoding.UTF8.GetBytes(text.Replace("\r\n", "\n").Replace('\r', '\n'))));

    /// <summary>One message per assertion that does not hold; empty when all hold.</summary>
    public static IReadOnlyList<string> Evaluate(
        IEnumerable<string> checks,
        bool succeeded,
        string text,
        Func<string, string>? substitute = null)
    {
        var failures = new List<string>();
        var root = JsonValue.ParseOrText(text);

        foreach (var raw in checks)
        {
            var check = (substitute?.Invoke(raw) ?? raw).Trim();

            if (check.StartsWith("poll:", StringComparison.Ordinal))
            {
                continue;
            }

            if (check == "ok")
            {
                if (!succeeded || ReportsFailure(root))
                {
                    failures.Add($"expected success, got error: {Short(text)}");
                }
            }
            else if (check == "err" || check.StartsWith("err:", StringComparison.Ordinal))
            {
                if (EvaluateError(check, succeeded, root, text) is { } failure)
                {
                    failures.Add(failure);
                }
            }
            else if (EvaluateComparison(check, root, text) is { } failure)
            {
                failures.Add(failure);
            }
        }

        return failures;
    }

    /// <summary>The values a path selects. Absent values are left out.</summary>
    public static List<object?> Select(string text, string path) =>
        [.. Resolve(JsonValue.ParseOrText(text), text, path).Values.Where(value => !ReferenceEquals(value, Missing))];

    private static bool ReportsFailure(object? root) => root is Dictionary<string, object?> map
        && ((map.TryGetValue("success", out var success) && success is false)
            || (map.ContainsKey("error") && map.Keys.All(key => key is "error" or "metadata" or "message")));

    private static string? EvaluateError(string check, bool succeeded, object? root, string text)
    {
        // A broken connection or a timeout says nothing about how the tool would have answered.
        if (text.StartsWith(ToolReply.TransportPrefix, StringComparison.Ordinal))
        {
            return $"expected a refusal, got no reply: {Short(text)}";
        }

        if (succeeded && !ReportsFailure(root))
        {
            return $"expected an error, got success: {Short(text)}";
        }

        if (check == "err")
        {
            return null;
        }

        var wanted = check[4..];

        var metadata =
            (root as Dictionary<string, object?>)?.GetValueOrDefault("metadata") as Dictionary<string, object?>;

        var code =
            Truthy(metadata?.GetValueOrDefault("error_code")) ?? Truthy(metadata?.GetValueOrDefault("failureReason"));

        var codeText = code is null ? "None" : JsonValue.Text(code);

        return codeText.Equals(wanted, StringComparison.OrdinalIgnoreCase)
            || text.Contains(wanted, StringComparison.OrdinalIgnoreCase)
            ? null
            : $"expected error {wanted}, got {codeText}: {Short(text)}";

        static object? Truthy(object? value) => value is null or "" or false ? null : value;
    }

    private static string? EvaluateComparison(string check, object? root, string text)
    {
        var match = Expression().Match(check);

        if (!match.Success)
        {
            return $"cannot parse check '{check}'";
        }

        var path = match.Groups[1].Value;
        var op = match.Groups[2].Value;
        var operand = match.Groups[3].Value.Trim();

        if (Arithmetic().Match(operand) is { Success: true } sum)
        {
            var left = long.Parse(sum.Groups[1].Value, CultureInfo.InvariantCulture);
            var right = long.Parse(sum.Groups[3].Value, CultureInfo.InvariantCulture);
            operand = (sum.Groups[2].Value == "+" ? left + right : left - right).ToString(CultureInfo.InvariantCulture);
        }

        var hash = path.StartsWith("@nsha:", StringComparison.Ordinal);

        if (hash)
        {
            path = path["@nsha:".Length..];
        }

        var length = path.StartsWith('#');
        var (values, every) = Resolve(root, text, length ? path[1..] : path);

        if (hash)
        {
            values =
                [.. values.Select(value =>
                    ReferenceEquals(value, Missing) ? value : NormalizedSha256(JsonValue.Text(value)))];
        }

        if (length)
        {
            values = [.. values.Select(Length)];
        }

        var expected = operand.Length > 0 ? JsonValue.ParseOrText(operand) : null;

        var results = values
            .Select(value => Compare(value, op, expected))
            .ToList();

        // An empty all* proves a negative claim ("no element has id 5") and never a positive one.
        var holds = results.Count > 0
            ? every ? results.All(result => result) : results.Any(result => result)
            : op == "!exists" || (every && op is ("!=" or "!~" or "notin"));

        if (holds)
        {
            return null;
        }

        var shown = string.Join(", ", values
            .Take(5)
            .Select(value => ReferenceEquals(value, Missing) ? "<missing>" : Short(JsonValue.Text(value), 160)));

        return $"{check}: got {(shown.Length > 0 ? shown : "<nothing>")}";
    }

    private static object? Length(object? value) => value switch
    {
        List<object?> list => (long)list.Count,
        Dictionary<string, object?> map => (long)map.Count,
        string text => (long)text.EnumerateRunes().Count(),
        _ => Missing,
    };

    /// <summary>
    /// JSON may write letters outside ASCII as \u0441. A check names them as they are read. Other escapes stay.
    /// </summary>
    private static string WithLetters(string text) => EscapedLetter().Replace(text, match =>
    {
        var letter = (char)int.Parse(match.Groups[1].Value, NumberStyles.HexNumber, CultureInfo.InvariantCulture);

        return letter > 127 ? letter.ToString() : match.Value;
    });

    private static (List<object?> Values, bool Every) Resolve(object? root, string text, string path)
    {
        if (path == "$text")
        {
            return ([WithLetters(text)], false);
        }

        if (path == "$")
        {
            return ([root], false);
        }

        List<object?> current = [root];
        var every = false;

        foreach (Match match in PathToken().Matches(path.StartsWith('$') ? path[1..] : path))
        {
            var token = match.Value;

            if (token == "all*")
            {
                every = every || current.Any(value => !ReferenceEquals(value, Missing));
            }

            current = [.. current.SelectMany(value => Step(value, token))];
        }

        return (current, every);
    }

    private static IEnumerable<object?> Step(object? value, string token)
    {
        // Metadata values are strings: descend into one that holds JSON.
        if (value is string { Length: > 0 } json && json[0] is '[' or '{' && !token.StartsWith(
            "..",
            StringComparison.Ordinal)
            && JsonValue.ParseOrText(json) is var parsed and (List<object?> or Dictionary<string, object?>))
        {
            value = parsed;
        }

        if (ReferenceEquals(value, Missing))
        {
            return [Missing];
        }

        if (token.StartsWith("..", StringComparison.Ordinal))
        {
            return [Find(value, token[2..])];
        }

        if (token is "*" or "all*")
        {
            return value switch
            {
                List<object?> list => list,
                Dictionary<string, object?> map => map.Values,
                _ => [Missing],
            };
        }

        if (token.StartsWith("[??", StringComparison.Ordinal))
        {
            return [value is List<object?> all ? Matching(all, token[3..^1]).ToList() : Missing];
        }

        if (token.StartsWith("[?", StringComparison.Ordinal))
        {
            return [value is List<object?> some
                ? Matching(some, token[2..^1]).DefaultIfEmpty(Missing).First()
                : Missing];
        }

        if (token.StartsWith("[\"", StringComparison.Ordinal))
        {
            return [Member(value, Regex.Replace(token[2..^2], @"\\(.)", "$1"))];
        }

        if (token.StartsWith('['))
        {
            var index = int.Parse(token[1..^1], CultureInfo.InvariantCulture);

            if (value is not List<object?> items)
            {
                return [Missing];
            }

            if (index < 0)
            {
                index += items.Count;
            }

            return [index >= 0 && index < items.Count ? items[index] : Missing];
        }

        return [Member(value is string text ? JsonValue.ParseOrText(text) : value, token)];
    }

    private static object? Member(object? value, string key) =>
        value is Dictionary<string, object?> map && map.TryGetValue(key, out var member) ? member : Missing;

    private static IEnumerable<object?> Matching(List<object?> items, string filter)
    {
        var split = filter.IndexOf('=');
        var key = split < 0 ? filter : filter[..split];
        var wanted = split < 0 ? "" : filter[(split + 1)..];

        return items.Where(item => item is Dictionary<string, object?> map
            && (map.TryGetValue(key, out var member) ? JsonValue.Text(member) : "") == wanted);
    }

    private static object? Find(object? value, string key)
    {
        IEnumerable<object?> children;

        if (value is Dictionary<string, object?> map)
        {
            if (map.TryGetValue(key, out var member))
            {
                return member;
            }

            children = map.Values;
        }
        else if (value is List<object?> list)
        {
            children = list;
        }
        else
        {
            return Missing;
        }

        return children.Select(child => Find(child, key)).FirstOrDefault(
            found => !ReferenceEquals(found, Missing),
            Missing);
    }

    private static bool Compare(object? actual, string op, object? expected)
    {
        if (ReferenceEquals(actual, Missing))
        {
            return op is "!exists" or "!=" or "!~";
        }

        return op switch
        {
            "exists" => true,
            "!exists" => false,
            "==" => LooselyEqual(actual, expected),
            "!=" => !LooselyEqual(actual, expected),
            ">=" or "<=" or ">" or "<" => TryNumber(actual, out var number) && TryNumber(expected, out var otherNumber)
                && op switch
                {
                    ">=" => number >= otherNumber,
                    "<=" => number <= otherNumber,
                    ">" => number > otherNumber,
                    _ => number < otherNumber,
                },
            "~" => Contains(actual, expected),
            "!~" => !Contains(actual, expected),
            "=~" => Regex.IsMatch(JsonValue.Text(actual), JsonValue.Text(expected), RegexOptions.Singleline),
            "has" => Includes(actual, expected),
            "in" => Options(expected).Any(option => LooselyEqual(actual, option)),
            "notin" => !Options(expected).Any(option => LooselyEqual(actual, option)),
            _ => throw new ArgumentException($"Unknown operator {op}", nameof(op)),
        };
    }

    private static bool Contains(object? actual, object? expected) =>
        JsonValue.Text(actual).ToLowerInvariant().Contains(
            JsonValue.Text(expected).ToLowerInvariant(),
            StringComparison.Ordinal);

    private static List<object?> Options(object? expected) => expected as List<object?> ?? [expected];

    private static bool LooselyEqual(object? actual, object? expected)
    {
        if (actual is long or double && expected is string wanted)
        {
            return JsonValue.Text(actual) == wanted;
        }

        if (actual is string text && expected is not string)
        {
            var parsed = JsonValue.ParseOrText(text);

            return parsed is not string
                ? JsonValue.AreEqual(parsed, expected)
                : text == JsonValue.Text(expected)
                    || (expected is bool flag && text.Equals(flag.ToString(), StringComparison.OrdinalIgnoreCase));
        }

        return JsonValue.AreEqual(actual, expected);
    }

    /// <summary>
    /// Every field of <paramref name="expected"/> appears in <paramref name="actual"/>; any list element may match.
    /// </summary>
    private static bool Includes(object? actual, object? expected)
    {
        if (actual is string text && expected is (Dictionary<string, object?> or List<object?>))
        {
            actual = JsonValue.ParseOrText(text);
        }

        return expected switch
        {
            Dictionary<string, object?> fields => actual is List<object?> list
                ? list.Any(item => Includes(item, expected))
                : actual is Dictionary<string, object?> map
                    && fields.All(field => map.TryGetValue(field.Key, out var member) && Includes(member, field.Value)),
            List<object?> items => actual is List<object?> candidates
                && items.All(item => candidates.Any(candidate => Includes(candidate, item))),
            _ => LooselyEqual(actual, expected),
        };
    }

    private static bool TryNumber(object? value, out double number)
    {
        switch (value)
        {
            case long or double: number = JsonValue.ToDouble(value); return true;
            case bool flag: number = flag ? 1 : 0; return true;
            case string text: return double.TryParse(
                text.Trim(),
                NumberStyles.Float,
                CultureInfo.InvariantCulture,
                out number);
            default: number = 0; return false;
        }
    }

    private static string Short(string text, int limit = 200) => text.Length <= limit ? text : text[..limit];
}
