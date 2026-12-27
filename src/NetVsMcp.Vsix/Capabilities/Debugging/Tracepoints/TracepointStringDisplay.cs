using System;
using System.Globalization;
using System.Text;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

// The debugger shortens the display of a long string (about 1,000 characters, then ..."). A tracepoint
// message keeps the whole string, quoted and escaped the way the expression evaluator shows it.
internal static class TracepointStringDisplay
{
    internal static readonly Guid VisualBasicLanguageId = new("3A12D0B8-C26C-11D0-B442-00A0244A1DD2");

    internal static bool IsShortened(string? display) =>
        display is { Length: > 512 } && display[0] == '"' && display.EndsWith("...\"", StringComparison.Ordinal);

    internal static string Format(string? text, bool visualBasic)
    {
        if (text is null) return "null";
        var builder = new StringBuilder(text.Length + 2).Append('"');
        foreach (var c in text)
        {
            if (visualBasic)
            {
                builder.Append(c == '"' ? "\"\"" : c.ToString());
                continue;
            }

            switch (c)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\0': builder.Append("\\0"); break;
                case '\a': builder.Append("\\a"); break;
                case '\b': builder.Append("\\b"); break;
                case '\f': builder.Append("\\f"); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                case '\v': builder.Append("\\v"); break;
                default:
                    if (char.IsControl(c)) builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else builder.Append(c);
                    break;
            }
        }

        return builder.Append('"').ToString();
    }
}
