using System;
using System.Collections.Generic;
using System.Text;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

internal sealed record TracepointMessagePart(string Text, bool Expression = false, bool Keyword = false);

internal static class TracepointMessageTemplate
{
    private static readonly string[] Keywords = { "$CALLSTACK", "$FUNCTION", "$ADDRESS", "$CALLER", "$PNAME", "$TNAME", "$TICK", "$PID", "$TID" };

    internal static IReadOnlyList<TracepointMessagePart> Parse(string message)
    {
        var result = new List<TracepointMessagePart>();
        var literal = new StringBuilder();
        void Flush() { if (literal.Length > 0) { result.Add(new(literal.ToString())); literal.Clear(); } }
        for (var i = 0; i < message.Length;)
        {
            var c = message[i];
            if (c == '\\' && i + 1 < message.Length && "{}$\\".IndexOf(message[i + 1]) >= 0)
            { literal.Append(message[i + 1]); i += 2; continue; }
            if ((c == '{' || c == '}') && i + 1 < message.Length && message[i + 1] == c)
            { literal.Append(c); i += 2; continue; }
            if (c == '{')
            {
                Flush();
                var start = ++i;
                var depth = 1;
                for (; i < message.Length; i++)
                {
                    c = message[i];
                    if (c == '"' || c == '\'')
                    {
                        var quote = c;
                        var verbatim = quote == '"' && i > start && message[i - 1] == '@';
                        for (i++; i < message.Length; i++)
                        {
                            if (!verbatim && message[i] == '\\') { i++; continue; }
                            if (message[i] != quote) continue;
                            if (verbatim && i + 1 < message.Length && message[i + 1] == quote) { i++; continue; }
                            break;
                        }
                    }
                    else if (c == '/' && i + 1 < message.Length && message[i + 1] == '*')
                    {
                        var end = message.IndexOf("*/", i + 2, StringComparison.Ordinal);
                        if (end < 0) throw new FormatException("Unterminated comment in tracepoint expression.");
                        i = end + 1;
                    }
                    else if (c == '{') depth++;
                    else if (c == '}' && --depth == 0) break;
                }
                if (i >= message.Length) throw new FormatException("Unterminated tracepoint expression.");
                result.Add(new(message.Substring(start, i - start), Expression: true));
                i++; continue;
            }
            if (c == '$')
            {
                string? keyword = null;
                foreach (var candidate in Keywords)
                    if (i + candidate.Length <= message.Length &&
                        string.CompareOrdinal(message, i, candidate, 0, candidate.Length) == 0 &&
                        (i + candidate.Length == message.Length || !char.IsLetterOrDigit(message[i + candidate.Length]) && message[i + candidate.Length] != '_'))
                    { keyword = candidate; break; }
                if (keyword is not null)
                { Flush(); result.Add(new(keyword, Keyword: true)); i += keyword.Length; continue; }
            }
            literal.Append(c); i++;
        }
        Flush();
        return result;
    }

    internal static string Render(IReadOnlyList<TracepointMessagePart> parts, Func<string, string> evaluate,
        Func<string, string> keyword, out string? error)
    {
        var text = new StringBuilder();
        var failures = new List<string>();
        foreach (var part in parts)
        {
            try { text.Append(part.Expression ? evaluate(part.Text) : part.Keyword ? keyword(part.Text) : part.Text); }
            catch (Exception ex)
            {
                // A failed evaluation is never retried: it may already have performed a side effect.
                failures.Add(ex.Message); text.Append("<error: ").Append(ex.Message).Append('>');
            }
        }
        error = failures.Count == 0 ? null : string.Join("; ", failures);
        return text.ToString();
    }
}
