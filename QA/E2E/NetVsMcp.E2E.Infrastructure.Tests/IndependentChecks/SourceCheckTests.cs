namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>Documents and edits, compared with the files.</summary>
public sealed class SourceCheckTests : IndependentCheckRun
{
    [Fact]
    public async Task DocumentLinesAreThoseOfTheFile()
    {
        var lines = Text(ProgramFile).Split('\n');

        Task Steps(TestCase test) =>
            Ok(test, "document_read", new { path = ProgramFile, startLine = 3, lineCount = 4 });

        Studio.Answer("document_read", Json.Write(new { text = string.Join("\r\n", lines[2..6]) }));
        await Accepts(Steps, typeof(DocumentTextCheck));
        Studio.Answer("document_read", Json.Write(new { text = string.Join('\n', lines[3..7]) }));
        await Rejects("differs from the file", Steps, typeof(DocumentTextCheck));
    }

    [Fact]
    public async Task EveryDeclarationIsListedAtItsPosition()
    {
        // A program written here, so that the expected positions are obvious.
        const string Source =
            "namespace Qa;\nclass Program\n{\n    [System.Obsolete]\n    static int Double(int x) => x;\n    static "
                + "void Main() { }\n}\n";

        var rows =
            new[]
            {
                "Qa namespace File.cs:1:1",
                "Program class File.cs:2:1",
                "Program.Double(int) File.cs:4:5",
                "Program.Main() File.cs:6:5"
            };

        Task Steps(TestCase test)
        {
            File.WriteAllText(Run.Files.PathOf("QaConsole/File.cs"), Source);

            return Ok(test, "code_document_symbols", new { documentPath = "QaConsole/File.cs" });
        }

        Studio.Answer("code_document_symbols", Json.Write(rows));
        await Accepts(Steps, typeof(DeclarationsCheck));
        Studio.Answer("code_document_symbols", Json.Write(rows.Select(row => row.Replace(":4:5", ":5:5"))));
        await Rejects("Double is not listed at 4:5", Steps, typeof(DeclarationsCheck));
    }

    [Fact]
    public async Task SavedBytesReflectEveryEdit()
    {
        Task Steps(TestCase test, string text)
        {
            File.WriteAllText(Run.Files.PathOf("QaConsole/New.cs"), text);

            return Ok(test, "document_save", new { path = "QaConsole/New.cs" });
        }

        await Accepts(test => Steps(test, "// head\r\nclass B {}\r\n"), typeof(SavedTextCheck));
        await Rejects("the file holds", test => Steps(test, "class A {}\n"), typeof(SavedTextCheck));
    }

    [Fact]
    public async Task ARenameHasToChangeDeclarationAndCall()
    {
        var original = Text(ProgramFile);

        void Buffer(string text) => Studio.Answer("document_read", Json.Write(new { text }));
        Task Steps(TestCase test) => Ok(test, "rename_symbol_apply");
        Buffer(original);

        Studio.Answer("rename_symbol_apply", _ =>
        {
            Buffer(Regex.Replace(original, @"\bDouble\b", "RenamedQa"));

            return (true, "{}");
        });

        await Accepts(Steps, typeof(RenamedTextCheck));
        Buffer(original);
        Studio.Answer("rename_symbol_apply", "{}");
        await Rejects("something else than the renamed source", Steps, typeof(RenamedTextCheck));
    }

    [Fact]
    public async Task AnUnsavedEditMayNotReachTheDisk()
    {
        var text = Text(ProgramFile);
        Studio.Answer("document_read", _ => (true, Json.Write(new { text })));
        Studio.Answer("edit_preview", "{}");

        async Task Steps(TestCase test)
        {
            await Ok(test, "edit_preview", new { startLine = 2 });
            var lines = Text(ProgramFile).Split('\n').ToList();
            lines.Insert(1, "// qa");
            text = string.Join('\n', lines);
            await Ok(test, "edit_approve");
        }

        await Accepts(Steps, typeof(EditBufferCheck), "S06-003");
        text = Text(ProgramFile);

        // Nothing reached the editor.
        await Rejects(
            "the editor holds something else",
            test => Ok(test, "edit_preview", new { startLine = 2 }).ContinueWith(
                _ => Ok(test, "edit_approve"),
                TaskScheduler.Default).Unwrap(),
            typeof(EditBufferCheck),
            "S06-003");

        Studio.Answer("edit_preview", _ =>
        {
            File.AppendAllText(Run.Files.PathOf(ProgramFile), "// qa");

            return (true, "{}");
        });

        await Rejects("changed the file", Steps, typeof(EditBufferCheck), "S06-003");
    }
}
