using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>The returned lines are those of the file.</summary>
internal sealed class DocumentTextCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "document_read")
        {
            return Task.CompletedTask;
        }

        var start = (int)(Sent.GetInteger("startLine") ?? 1);

        var expected = string.Join(
            '\n',
            Source(Sent.GetString("path")!).Split('\n').Skip(start - 1).Take((int)Sent.GetInteger("lineCount")!));

        Require(
            Sources.Normalize(Result.GetString("text")!).TrimEnd('\n') == expected.TrimEnd('\n'),
            "the text differs from the file");

        Proven(new { path = Sent.Get("path"), characters = expected.Length });

        return Task.CompletedTask;
    }
}

/// <summary>Every declaration a separate parse of the file finds is listed at its position.</summary>
internal sealed class DeclarationsCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var tree = CSharpSyntaxTree.ParseText(SharedFile.ReadAllText(PathOf(Sent.GetString("documentPath")!)));

        Require(
            tree.GetDiagnostics().All(diagnostic => diagnostic.Severity != DiagnosticSeverity.Error),
            "the fixture source does not parse");

        var declarations = tree.GetRoot().DescendantNodes()
            .Select(node => (Node: node, Token: node switch
        {
            BaseTypeDeclarationSyntax type => type.Identifier,
            BaseNamespaceDeclarationSyntax ns => ns.Name.GetFirstToken(),
            MethodDeclarationSyntax method => method.Identifier,
            PropertyDeclarationSyntax property => property.Identifier,
            VariableDeclaratorSyntax { Parent.Parent: FieldDeclarationSyntax } field => field.Identifier,
            _ => default,
        }))
            .Where(entry => entry.Token != default)
            .Select(entry =>
                (Name: entry.Token.ValueText, Start: entry.Node.GetLocation().GetLineSpan().StartLinePosition))
            .ToArray();

        Require(
            new[] { "Program", "Main", "Double" }.All(name =>
                declarations.Any(declaration => declaration.Name == name)),
            "the parse misses a known declaration");

        var rows = Result.Items().OfType<string>().ToArray();

        foreach (var (name, start) in declarations)
        {
            Require(
                rows.Any(row =>
                    Regex.IsMatch(row, $@"(?:^|\.){Regex.Escape(name)}(?:\s|\()")
                        && row.EndsWith($":{start.Line + 1}:{start.Character + 1}", StringComparison.Ordinal)),
                $"{name} is not listed at {start.Line + 1}:{start.Character + 1}");
        }

        Proven(new { step.Tool, declarations = declarations.Length });

        return Task.CompletedTask;
    }
}

/// <summary>The replies name exactly the declaration, uses and implementations that the source files have.</summary>
internal sealed class SymbolSourcesCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool is "code_go_to_definition" or "code_find_references")
        {
            const string Program = "QaConsole/Program.cs";
            var lines = SourceLines(Program);
            var declarationLine = Sources.Marker(lines, "declLine");

            var places = Uses(lines, "Double", "//").ToLookup(
                place => place.StartsWith($"{declarationLine}:", StringComparison.Ordinal),
                place => $"{Program}:{place}");

            Require(places[true].Count() == 1 && places[false].Any(), "Double is not declared once and used");

            var named = step.Tool == "code_go_to_definition"
                ? Result.Items().Cast<string>()
                : Result.Items("references").Select(reference => reference.GetString("location")!);

            var expected = places[step.Tool == "code_go_to_definition"];

            Require(
                named.Order().SequenceEqual(expected.Order()),
                $"the source has {string.Join(", ", expected)}, the reply {string.Join(", ", named)}");

            Proven(new { step.Tool, expected });
        }
        else
        {
            var shapes = Source("QaConsole/Shapes.cs");

            var classes = Regex.Matches(shapes, @"class\s+(\w+)[^\n]*:[^\n]*\bIShape\b")
                .Select(match => "QaConsole." + match.Groups[1].Value)
                .Order()
                .ToArray();

            var named = Result.Items("implementations").Select(item => item.GetString("symbol")!).Order().ToArray();

            Require(
                classes.Length > 0 && named.SequenceEqual(classes),
                $"the source has {string.Join(", ", classes)}, the reply {string.Join(", ", named)}");

            Proven(new { step.Tool, classes });
        }

        return Task.CompletedTask;
    }
}

/// <summary>Search results are real occurrences, found again by reading the files.</summary>
internal sealed class SourceSearchCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool == "find_in_files")
        {
            var query = Sent.GetString("query")!;
            var pattern = new Regex(Sent.IsTrue("useRegex") ? query : Regex.Escape(query));

            var occurrences = Sources.Attributes(Test.Run.Files.MainSolution, "Project", "Path")
                .SelectMany(attribute =>
                    ProjectSources(Path.GetDirectoryName(PathOf(attribute))!, Sent.GetString("filePattern") ?? "*"))
                .Distinct()
                .SelectMany(file =>
                    SharedFile.ReadAllLines(file).SelectMany((line, i) =>
                        pattern.Matches(line).Select(match =>
                            $"{Relative(file)}:{i + 1}:{match.Index + 1} {match.Value}")))
                .ToHashSet();

            Require(occurrences.Count > 0, "the files have no occurrence");

            foreach (var row in Result.Items())
            {
                var hit = $"{Sources.Slashes(row.GetString("position")!)} {row.GetString("matchText")}";
                Require(occurrences.Contains(hit), "not in the files: " + hit);
            }

            Proven(new { query, occurrences = occurrences.Count, returned = Result.Items().Count });
        }
        else
        {
            var hits = Source(Sent.GetString("path")!).Split('\n')
                .SelectMany((line, i) => Regex.Matches(line, @"\bMain\b").Select(match => $"{i + 1}:{match.Index + 1}"))
                .ToArray();

            Require(
                hits.Length == 1 && Result.Items("matches").FirstOrDefault().GetString("position") == hits[0],
                "the file has Main at " + string.Join(", ", hits));

            Proven(new { step.Tool, hits });
        }

        return Task.CompletedTask;
    }

    private string Relative(string file) => Sources.Slashes(Path.GetRelativePath(Test.Run.Files.Root, file));

    internal static IEnumerable<string> ProjectSources(string folder, string pattern) =>
        Directory.EnumerateFiles(folder, pattern, SearchOption.AllDirectories).Where(file =>
            !Regex.IsMatch(file, @"[\\/](?:bin|obj|\.vs)[\\/]"));
}

/// <summary>The file on disk is what the write, insert and replace steps add up to.</summary>
internal sealed class SavedTextCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "document_save")
        {
            return Task.CompletedTask;
        }

        var text = Source(Sent.GetString("path")!);
        Require(text == "// head\nclass B {}\n", "the file holds: " + text);
        Proven(new { text });

        return Task.CompletedTask;
    }
}

/// <summary>The editor holds exactly the approved edit and the file on disk has not changed.</summary>
internal sealed class EditBufferCheck(TestCase test) : IndependentCheck(test)
{
    private const string Document = "QaConsole/Program.cs";

    private byte[] _disk = [];
    private string _original = "";

    public override async Task Start()
    {
        _disk = SharedFile.ReadAllBytes(PathOf(Document));
        _original = await ReadBuffer(Document);
    }

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        Require(SharedFile.ReadAllBytes(PathOf(Document)).SequenceEqual(_disk), "an unsaved edit changed the file");
        var expected = _original;

        if (Test.Id == "S06-003" && step.Tool == "edit_approve")
        {
            // The case previews an insertion before the line its first step names.
            var lines = _original.Split('\n').ToList();
            lines.Insert((int)CallsOf("edit_preview").First().Arguments.GetInteger("startLine")! - 1, "// qa");
            expected = string.Join('\n', lines);
        }

        // In S06-005 another edit comes between preview and approval, so the approval must change nothing.
        if (Test.Id == "S06-005" && number >= 2)
        {
            expected = "// concurrent\n" + _original;
        }

        Require(await ReadBuffer(Document) == expected, $"the editor holds something else after {step.Tool}");
        Proven(new { step.Tool, sha256 = ReplyCheck.NormalizedSha256(expected) });
    }
}

/// <summary>Only the declaration and the call of the symbol changed.</summary>
internal sealed class RenamedTextCheck(TestCase test) : IndependentCheck(test)
{
    private const string Document = "QaConsole/Program.cs";

    private string _original = "";

    public override async Task Start() => _original = await ReadBuffer(Document);

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "rename_symbol_apply")
        {
            return;
        }

        var symbol = new Regex(@"\bDouble\b");
        Require(symbol.Count(_original) == 2, "the fixture no longer names the symbol twice");

        Require(
            await ReadBuffer(Document) == symbol.Replace(_original, "RenamedQa"),
            "the editor holds something else than the renamed source");

        Proven(new { renamed = 2 });
    }
}

/// <summary>Formatting keeps every token, a second run changes nothing, and nothing is saved.</summary>
internal sealed partial class FormattedTextCheck(TestCase test) : IndependentCheck(test)
{
    private string? _formatted;

    [GeneratedRegex(@"""(?:\\.|[^""\\])*""|\w+|[^\s]")]
    private static partial Regex Token();

    [GeneratedRegex(@"(?m)^\s*using\s+[^;]+;\s*")]
    private static partial Regex Usings();

    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        if (step.Tool != "document_read")
        {
            return Task.CompletedTask;
        }

        Require(Test.Run.Files.DescribeDifferences() is null, "formatting saved the file");
        var text = Sources.Normalize(Result.GetString("text")!);

        if (_formatted is null)
        {
            Require(
                Tokens(text).SequenceEqual(Tokens(Source(Sent.GetString("path")!))),
                "formatting changed more than white space and usings");
        }
        else
        {
            Require(text == _formatted, "the second run changed the text again");
        }

        _formatted = text;
        Proven(new { characters = text.Length });

        return Task.CompletedTask;
    }

    private static IEnumerable<string> Tokens(string text) =>
        Token().Matches(Usings().Replace(text, "")).Select(match => match.Value);
}

/// <summary>The replies name exactly the places where the Visual Basic sources have the symbol.</summary>
internal sealed class VisualBasicSourcesCheck(TestCase test) : IndependentCheck(test)
{
    public override Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var (declaring, calling) = (Value("vbDeclFile"), Value("vbFile"));
        var declarations = Uses(SourceLines(declaring), "Twice", "'").Select(place => $"{declaring}:{place}").ToArray();
        var uses = Uses(SourceLines(calling), "Twice", "'").Select(place => $"{calling}:{place}").ToArray();
        Require(declarations.Length == 1 && uses.Length > 0, "Twice is not declared once and used");

        var renames = step.Tool == "rename_symbol_preview";
        var expected = renames ? [.. declarations, .. uses] : uses;

        var named = renames
            ? (Result.Get("changes") as Dictionary<string, object?> ?? []).SelectMany(file =>
                file.Value.Items().Select(change => $"{file.Key}:{change.GetString("start")}"))
            : Result.Items("references").Select(reference => reference.GetString("location")!);

        Require(
            named.Order().SequenceEqual(expected.Order()),
            $"the source has {string.Join(", ", expected)}, the reply {string.Join(", ", named)}");

        Proven(new { step.Tool, expected });

        return Task.CompletedTask;
    }
}

/// <summary>Lines and the definition's position are those of the file.</summary>
internal sealed class SmokeDocumentCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var program = Value("program");
        var lines = SourceLines(program);

        var read =
            Sources.Normalize(CallsOf("document_read").Last().Reply.Value.GetString("text")!).TrimEnd('\n').Split('\n');

        Require(
            read.Select(line => line.TrimEnd()).SequenceEqual(lines.Take(10).Select(line => line.TrimEnd())),
            "the text differs from the file");

        var reply = Sources.Slashes(CallsOf("code_go_to_definition").Last().Reply.Text.Replace(@"\\", "/"));
        var position = Regex.Match(reply, Regex.Escape(Sources.Slashes(program)) + @":(\d+):(\d+)");
        Require(position.Success, "no position in the definition reply");
        var name = Regex.Match(lines[Number("callLine") - 1][(Number("callColumn") - 1)..], @"\A\w+").Value;

        var target =
            lines[int.Parse(position.Groups[1].Value, CultureInfo.InvariantCulture) - 1][(int.Parse(
                position.Groups[2].Value,
                CultureInfo.InvariantCulture) - 1)..];

        Require(
            name.Length > 0 && target.StartsWith(name, StringComparison.Ordinal),
            $"{name} is not declared at {position.Value}");

        Proven(new { lines = read.Length, definition = position.Value, name });

        return Task.CompletedTask;
    }

    private int Number(string name) => int.Parse(Value(name), CultureInfo.InvariantCulture);
}

/// <summary>Every hit is in the files, and as many are returned as there are, up to the limit.</summary>
internal sealed class SmokeSearchCheck(TestCase test) : IndependentCheck(test)
{
    private static readonly string[] Extensions = [".cs", ".vb", ".fs", ".razor", ".csproj", ".xaml"];

    public override Task Finish()
    {
        var query = Value("searchText");

        var files = Sources.Attributes(Test.Run.Files.MainSolution, "Project", "Path")
            .SelectMany(attribute => SourceSearchCheck.ProjectSources(Path.GetDirectoryName(PathOf(attribute))!, "*"))
            .Where(file => Extensions.Contains(Path.GetExtension(file)))
            .Distinct();

        string PlaceOf(string file, int line) =>
            $"{Sources.Slashes(Path.GetRelativePath(Test.Run.Files.Root, file))}:{line}".ToLowerInvariant();

        var onDisk = files
            .SelectMany(file =>
                SharedFile.ReadAllLines(file)
                    .Select((text, index) => (Text: text, Line: index + 1))
                    .Where(entry => entry.Text.Contains(query, StringComparison.OrdinalIgnoreCase))
                    .Select(entry => PlaceOf(file, entry.Line)))
            .ToHashSet();

        var hits = Result.Items()
            .Select(record =>
                Regex.Replace(Sources.Slashes(record.GetString("position")!), @":\d+\z", "").ToLowerInvariant())
            .ToHashSet();

        Require(
            hits.Count > 0 && hits.IsSubsetOf(onDisk),
            "not in the files: " + string.Join(", ", hits.Except(onDisk)));

        Require(
            hits.Count == Math.Min(10, onDisk.Count),
            $"{hits.Count} hits, {onDisk.Count} matching lines in the files");

        Proven(new { hits = hits.Count, onDisk = onDisk.Count });

        return Task.CompletedTask;
    }
}
