using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Linq;

namespace NetVsMcp.Vsix.Capabilities.Projects;

/// <summary>
/// Adds and removes items in the text of a project file, so everything the edit does not touch keeps its bytes:
/// encoding, line endings, quotes, spaces in tags. Writing the parsed document back would normalize all of these.
/// </summary>
internal sealed class ProjectFileXml
{
    private static readonly Regex DeclaredEncoding = new(
        @"\A<\?xml\b[^>]*?\bencoding\s*=\s*[""']([^""']+)[""']", RegexOptions.CultureInvariant);

    private readonly Encoding encoding;
    private readonly string newLine;
    private string text = string.Empty;
    private int[] lineStarts = Array.Empty<int>();

    private ProjectFileXml(string text, Encoding encoding)
    {
        this.encoding = encoding;
        newLine = text.Contains("\r\n") ? "\r\n" : text.Contains("\n") ? "\n" : Environment.NewLine;
        SetText(text);
    }

    /// <summary>The current content. Each edit replaces it, so elements read before an edit cannot be used after it.</summary>
    public XDocument Document { get; private set; } = null!;

    public static ProjectFileXml Load(string path) => Parse(File.ReadAllBytes(path));

    public void Save(string path) => File.WriteAllBytes(path, Serialize());

    internal static ProjectFileXml Parse(byte[] bytes)
    {
        string text;
        Encoding encoding;
        using (var reader = new StreamReader(new MemoryStream(bytes), EncodingWithoutBom(bytes), detectEncodingFromByteOrderMarks: true))
        {
            text = reader.ReadToEnd();
            encoding = reader.CurrentEncoding;
        }

        if (encoding is UTF8Encoding)
        {
            encoding = new UTF8Encoding(bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF);
        }

        var project = new ProjectFileXml(text, encoding);
        if (!project.Serialize().SequenceEqual(bytes))
        {
            throw new InvalidOperationException(
                $"The project file is not valid {encoding.WebName} text, so it was not changed. Save it in the encoding it declares.");
        }

        return project;
    }

    internal byte[] Serialize() => encoding.GetPreamble().Concat(encoding.GetBytes(text)).ToArray();

    /// <summary>Adds the item after the others of the first ItemGroup without a condition, or in a new ItemGroup.</summary>
    public void AddItem(string itemName, string include, string? hintPath = null)
    {
        var root = Document.Root!;
        var rootName = TagName(Locate(root).Start);
        var prefix = rootName.Substring(0, rootName.IndexOf(':') + 1);

        string Item(string? indent)
        {
            var start = $"<{prefix}{itemName} Include=\"{Escape(include)}\"";
            if (hintPath is null)
            {
                return start + " />";
            }

            var hint = $"<{prefix}HintPath>{Escape(hintPath.Trim())}</{prefix}HintPath>";
            return start + ">" + OnOwnLine(hint, indent + IndentUnit()) + OnOwnLine($"</{prefix}{itemName}>", indent);

            string OnOwnLine(string content, string? line) => indent is null ? content : newLine + line + content;
        }

        var itemGroup = root.Elements().FirstOrDefault(element =>
            element.Name.LocalName == "ItemGroup" && element.Attribute("Condition") is null);

        if (itemGroup is not null)
        {
            Append(itemGroup, Item);
            return;
        }

        Append(root, indent => indent is null
            ? $"<{prefix}ItemGroup>{Item(null)}</{prefix}ItemGroup>"
            : $"<{prefix}ItemGroup>{newLine}{indent}{IndentUnit()}{Item(indent + IndentUnit())}{newLine}{indent}</{prefix}ItemGroup>");
    }

    /// <summary>Removes the items with the lines they leave empty, and an ItemGroup that held nothing else.</summary>
    public void RemoveItems(IEnumerable<XElement> items)
    {
        var removed = new HashSet<XElement>(items);
        foreach (var group in removed.Select(item => item.Parent!).Distinct().ToArray())
        {
            if (group.Name.LocalName == "ItemGroup" && !group.HasAttributes && group.Nodes().All(IsRemovedOrBlank))
            {
                removed.ExceptWith(group.Elements());
                removed.Add(group);
            }
        }

        var remaining = text;
        foreach (var element in removed.Select(Locate).OrderByDescending(element => element.Start))
        {
            var (start, end) = WithItsLine(element);
            remaining = remaining.Remove(start, end - start);
        }

        SetText(remaining);

        bool IsRemovedOrBlank(XNode node) =>
            node is XElement element ? removed.Contains(element) : node is XText blank && string.IsNullOrWhiteSpace(blank.Value);
    }

    /// <summary>Puts new content at the end of an element. <paramref name="build"/> gets the indentation of the new line,
    /// or null where the file keeps everything on one line.</summary>
    private void Append(XElement parent, Func<string?, string> build)
    {
        var place = Locate(parent);
        var children = parent.Elements().ToArray();
        var parentIndent = IndentOf(place.Start);
        var childIndent = children.Select(child => IndentOf(Locate(child).Start)).LastOrDefault(indent => indent is not null);
        var indent = childIndent ?? (children.Length == 0 && parentIndent is not null ? parentIndent + IndentUnit() : null);
        var added = indent is null ? build(null) : newLine + indent + build(indent);
        var closingLine = indent is null ? string.Empty : newLine + parentIndent;

        if (place.ContentStart == place.End)
        {
            // <ItemGroup /> gets a start and an end tag.
            var startTag = text.Substring(place.Start, place.End - place.Start - "/>".Length).TrimEnd() + ">";
            SetText(text.Substring(0, place.Start) + startTag + added + closingLine + $"</{TagName(place.Start)}>" + text.Substring(place.End));
            return;
        }

        var contentEnd = place.ContentEnd;
        while (contentEnd > place.ContentStart && char.IsWhiteSpace(text[contentEnd - 1]))
        {
            contentEnd--;
        }

        var hasClosingLine = text.IndexOf('\n', contentEnd, place.ContentEnd - contentEnd) >= 0;
        SetText(text.Insert(contentEnd, hasClosingLine ? added : added + closingLine));
    }

    private void SetText(string value)
    {
        Document = XDocument.Parse(value, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
        text = value;
        lineStarts = new[] { 0 }.Concat(Regex.Matches(value, @"\r\n|\r|\n").Cast<Match>().Select(line => line.Index + line.Length)).ToArray();
    }

    /// <summary>Where an element stands in the text. For an empty-element tag, the content starts and ends at the element's end.</summary>
    private readonly struct Place(int start, int contentStart, int contentEnd, int end)
    {
        public int Start { get; } = start;
        public int ContentStart { get; } = contentStart;
        public int ContentEnd { get; } = contentEnd;
        public int End { get; } = end;
    }

    private Place Locate(XElement element)
    {
        // The reported position is that of the name, after the "<".
        var info = (IXmlLineInfo)element;
        var start = lineStarts[info.LineNumber - 1] + info.LinePosition - 2;
        var contentStart = TagEnd(start);
        if (text[contentStart - 2] == '/')
        {
            return new Place(start, contentStart, contentStart, contentStart);
        }

        var position = contentStart;
        for (var depth = 1; ;)
        {
            var tag = text.IndexOf('<', position);
            position = TagEnd(tag);
            if (text[tag + 1] == '/')
            {
                if (--depth == 0)
                {
                    return new Place(start, contentStart, tag, position);
                }
            }
            else if (text[tag + 1] is not ('!' or '?') && text[position - 2] != '/')
            {
                depth++;
            }
        }
    }

    /// <summary>The position after the tag, comment, CDATA section or processing instruction that starts here.</summary>
    private int TagEnd(int start)
    {
        foreach (var (open, close) in new[] { ("<!--", "-->"), ("<![CDATA[", "]]>"), ("<?", "?>") })
        {
            if (string.CompareOrdinal(text, start, open, 0, open.Length) == 0)
            {
                return text.IndexOf(close, start + open.Length, StringComparison.Ordinal) + close.Length;
            }
        }

        var position = start;
        while (text[position] != '>')
        {
            // A ">" may stand inside an attribute value.
            position = text[position] is '"' or '\'' ? text.IndexOf(text[position], position + 1) + 1 : position + 1;
        }

        return position + 1;
    }

    private string TagName(int start)
    {
        var end = text.IndexOfAny([' ', '\t', '\r', '\n', '/', '>'], start);
        return text.Substring(start + 1, end - start - 1);
    }

    /// <summary>The indentation of an element that is the first on its line, otherwise null.</summary>
    private string? IndentOf(int start)
    {
        var line = start;
        while (line > 0 && text[line - 1] is ' ' or '\t')
        {
            line--;
        }

        return line == 0 || text[line - 1] is '\n' or '\r' ? text.Substring(line, start - line) : null;
    }

    private string IndentUnit()
    {
        var rootIndent = IndentOf(Locate(Document.Root!).Start) ?? string.Empty;
        var indent = Document.Root!.Elements().Select(element => IndentOf(Locate(element).Start)).FirstOrDefault(found => found is not null);
        return indent is not null && indent.Length > rootIndent.Length ? indent.Substring(rootIndent.Length) : "  ";
    }

    private (int Start, int End) WithItsLine(Place element)
    {
        var end = element.End;
        while (end < text.Length && text[end] is ' ' or '\t')
        {
            end++;
        }

        var lineStart = element.Start - (IndentOf(element.Start)?.Length ?? 0);
        var aloneOnItsLine = IndentOf(element.Start) is not null && lineStart > 0 && end < text.Length && text[end] is '\r' or '\n';
        if (!aloneOnItsLine)
        {
            return (element.Start, element.End);
        }

        var lineBreak = lineStart >= 2 && text[lineStart - 1] == '\n' && text[lineStart - 2] == '\r' ? 2 : 1;
        return (lineStart - lineBreak, end);
    }

    private string Escape(string value)
    {
        var escaped = new StringBuilder();
        for (var index = 0; index < value.Length; index++)
        {
            var character = char.IsSurrogatePair(value, index) ? value.Substring(index++, 2) : value[index].ToString();
            escaped.Append(character switch
            {
                "&" => "&amp;",
                "<" => "&lt;",
                ">" => "&gt;",
                "\"" => "&quot;",
                _ when encoding.GetString(encoding.GetBytes(character)) == character => character,
                _ => $"&#x{char.ConvertToUtf32(character, 0):X};"
            });
        }

        return escaped.ToString();
    }

    private static Encoding EncodingWithoutBom(byte[] bytes)
    {
        var start = Encoding.ASCII.GetString(bytes, 0, Math.Min(bytes.Length, 200));
        var declared = DeclaredEncoding.Match(start);
        if (declared.Success)
        {
            var encoding = Encoding.GetEncoding(declared.Groups[1].Value);
            // The declaration was readable byte by byte, so a file that says "utf-16" here is not.
            if (encoding.GetByteCount("<") == 1)
            {
                return encoding;
            }
        }

        return new UTF8Encoding(false);
    }
}
