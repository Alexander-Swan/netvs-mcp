using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using NetVsMcp.Vsix.Capabilities.Editing;
using Xunit;

namespace NetVsMcp.Vsix.Tests.Editing;

public sealed class EditorCapabilityServiceFindResultsTests
{
    private static readonly Dictionary<string, string> Files = new(StringComparer.OrdinalIgnoreCase)
    {
        [@"C:\src\B.cs"] = "class B\n{\n    [DebuggerDisplay(\"b\")]\n    int x;\n}\n",
        [@"C:\src\A.cs"] = "using System.Diagnostics;\n[DebuggerStepThrough]\nclass A { }\n",
        [@"C:\src\Notes.txt"] = "DebuggerHidden in a note\n",
    };

    private static TextSearchResultProbe Search(string query, bool regex = false, int max = 50, int context = 0, bool matchCase = false, bool wholeWord = false) =>
        new(EditorCapabilityService.SearchFiles(Files.Keys, path => Files[path], query, matchCase, wholeWord, regex, max, context, CancellationToken.None));

    [Fact]
    public void SearchFiles_FindsRegexMatchesAcrossFilesInPathOrder()
    {
        var result = Search(@"Debugger\w+", regex: true);

        Assert.Equal(new[] { "DebuggerStepThrough", "DebuggerDisplay", "DebuggerHidden" }, result.MatchTexts);
        Assert.Equal(new[] { @"C:\src\A.cs:2:2", @"C:\src\B.cs:3:6", @"C:\src\Notes.txt:1:1" }, result.Positions);
        Assert.False(result.Truncated);
    }

    [Fact]
    public void SearchFiles_ReturnsTheRequestedContextLines()
    {
        var match = Search("DebuggerDisplay", context: 1).Single;

        Assert.Equal(new[] { "{" }, match.ContextBefore);
        Assert.Equal(new[] { "    int x;" }, match.ContextAfter);
    }

    [Fact]
    public void SearchFiles_TruncatesOnlyWhenAMatchWasLeftOut()
    {
        Assert.True(Search(@"Debugger\w+", regex: true, max: 2).Truncated);
        Assert.Equal(2, Search(@"Debugger\w+", regex: true, max: 2).MatchTexts.Length);
        Assert.False(Search(@"Debugger\w+", regex: true, max: 3).Truncated);
    }

    [Theory]
    [InlineData("^needle")]
    [InlineData("(one|two)$")]
    public void SearchFiles_ALineAnchorReportsTheMatchLeftOutInALaterFile(string query)
    {
        var texts = new Dictionary<string, string> { ["A"] = "needle one\r\n", ["B"] = "first\r\nneedle two\r\nlast\r\n" };

        var result = EditorCapabilityService.SearchFiles(texts.Keys, path => texts[path], query, false, false, true, 1, 0, CancellationToken.None);

        Assert.Single(result.Matches);
        Assert.True(result.Truncated);
    }

    [Fact]
    public void SearchFiles_KeepsItsMatchesWhenThePatternIsSlowOnTheNextFileAsAWhole()
    {
        var texts = new Dictionary<string, string> { ["A"] = "needle", ["B"] = string.Concat(Enumerable.Repeat(" \n", 40_000)) };

        var result = EditorCapabilityService.SearchFiles(texts.Keys, path => texts[path], @"\s*\s*needle", false, false, true, 1, 0, CancellationToken.None);

        Assert.Single(result.Matches);
        Assert.False(result.Truncated);
    }

    [Fact]
    public void FilesUnder_SkipsAFolderItMayNotRead()
    {
        var root = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), "netvs-find-" + Guid.NewGuid().ToString("N")));
        var closed = root.CreateSubdirectory("closed");
        var open = root.CreateSubdirectory("open");
        var rule = new System.Security.AccessControl.FileSystemAccessRule(System.Security.Principal.WindowsIdentity.GetCurrent().User,
            System.Security.AccessControl.FileSystemRights.ListDirectory, System.Security.AccessControl.AccessControlType.Deny);
        File.WriteAllText(Path.Combine(root.FullName, "a.txt"), "");
        File.WriteAllText(Path.Combine(closed.FullName, "b.txt"), "");
        File.WriteAllText(Path.Combine(open.FullName, "c.txt"), "");
        var access = closed.GetAccessControl();
        access.AddAccessRule(rule);
        closed.SetAccessControl(access);
        try
        {
            var files = EditorCapabilityService.FilesUnder(root.FullName, CancellationToken.None);

            Assert.Equal(new[] { "a.txt", "c.txt" }, files.Select(Path.GetFileName).OrderBy(name => name));
        }
        finally
        {
            access.RemoveAccessRule(rule);
            closed.SetAccessControl(access);
            root.Delete(recursive: true);
        }
    }

    [Fact]
    public void SearchFiles_SkipsFilesWithoutText()
    {
        var result = EditorCapabilityService.SearchFiles(Files.Keys, path => path.EndsWith(".txt") ? null : Files[path],
            "DebuggerHidden", false, false, false, 50, 0, CancellationToken.None);

        Assert.Empty(result.Matches);
    }

    [Fact]
    public void SearchFiles_HonorsMatchCaseAndWholeWord()
    {
        Assert.Empty(Search("debuggerdisplay", matchCase: true).MatchTexts);
        Assert.Single(Search("debuggerdisplay").MatchTexts);
        Assert.Empty(Search("Debugger", wholeWord: true).MatchTexts);
    }

    [Theory]
    [InlineData(null, 3)]
    [InlineData("*.*", 3)]
    [InlineData("*.cs", 2)]
    [InlineData("*.txt; *.CS", 3)]
    [InlineData("A.?s", 1)]
    [InlineData("*.xaml", 0)]
    public void FilterByPattern_MatchesFileNames(string? pattern, int count) =>
        Assert.Equal(count, EditorCapabilityService.FilterByPattern(Files.Keys, pattern).Count);

    [Fact]
    public void ReadSearchableFile_SkipsBinaryFiles()
    {
        var dir = Path.Combine(Path.GetTempPath(), "netvs-find-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        try
        {
            var text = Path.Combine(dir, "a.cs");
            var binary = Path.Combine(dir, "a.dll");
            File.WriteAllText(text, "class A { }");
            File.WriteAllBytes(binary, new byte[] { 0x4D, 0x5A, 0x00, 0x01 });

            Assert.Equal("class A { }", EditorCapabilityService.ReadSearchableFile(text));
            Assert.Null(EditorCapabilityService.ReadSearchableFile(binary));
            Assert.Null(EditorCapabilityService.ReadSearchableFile(Path.Combine(dir, "missing.cs")));
        }
        finally
        {
            Directory.Delete(dir, recursive: true);
        }
    }

    private sealed class TextSearchResultProbe(TextSearchResult result)
    {
        public bool Truncated => result.Truncated;
        public string[] MatchTexts => result.Matches.Select(match => match.MatchText).ToArray();
        public string[] Positions => result.Matches.Select(match => $"{match.Path}:{match.Line}:{match.Column}").ToArray();
        public TextSearchMatch Single => Assert.Single(result.Matches);
    }
}
