using System.Runtime.CompilerServices;

namespace NetVsMcp.E2E.Infrastructure.Tests.CaseRules;

/// <summary>Keeps the test code as readable as it was agreed on 2026-12-24.</summary>
public sealed partial class StyleTests
{
    private const int LongestLine = 120;

    [GeneratedRegex("""\$*\x22{3}.*?\x22{3}|\$*"(?:[^"\\]|\\.)*"|@"(?:[^"]|"")*\x22""")]
    private static partial Regex Literal();

    [GeneratedRegex(@"^\s*(else )?(if|foreach|for|while|using) ?\(.*\) *[^\s{].*;\s*$")]
    private static partial Regex StatementOnTheSameLine();

    [GeneratedRegex(@"public (async )?Task (S\d\d|REG|SMK)_?\w*\d")]
    private static partial Regex CaseIdInName();

    [GeneratedRegex(@"[(\s,](?<name>[a-hk-wz]) =>")]
    private static partial Regex OneLetterParameter();

    [Fact]
    public void LinesAreShort() => AssertNone(line => line.Length > LongestLine);

    [Fact]
    public void BodiesHaveTheirOwnLine() => AssertNone(StatementOnTheSameLine().IsMatch);

    [Fact]
    public void MethodNamesHoldNoCaseId() => AssertNone(CaseIdInName().IsMatch);

    [Fact]
    public void ParametersHaveNames() => AssertNone(line => OneLetterParameter().IsMatch(Literal().Replace(line, "")));

    [Fact]
    public void FilesHoldOneTopic()
    {
        var tests = TestProjects.SourceFiles(TestProjects.Cases);

        Assert.All(tests, file => Assert.InRange(File.ReadLines(file).Count(), 1, 450));
    }

    /// <summary>Everything that is not a self-test reads through <see cref="SharedFile"/>.</summary>
    [Fact]
    public void NoOtherReadIsLeft()
    {
        var found = new[] { TestProjects.Cases, TestProjects.Infrastructure }
            .SelectMany(TestProjects.SourceFiles)
            .Where(file => Path.GetFileName(file) != "SharedFile.cs")
            .SelectMany(file =>
                File.ReadLines(file).Select((line, i) => (Line: line, Place: $"{Path.GetFileName(file)}:{i + 1}")))
            .Where(entry => Regex.IsMatch(
                entry.Line,
                @"\bFile\.(?:Read|OpenRead|OpenText)|XDocument\.Load|XElement\.Load"
                    + @"|new StreamReader\(|FileAccess\.Read,"))
            .Select(entry => $"{entry.Place} {entry.Line.Trim()}")
            .ToArray();

        Assert.True(found.Length == 0, string.Join('\n', found));
    }

    private static void AssertNone(Func<string, bool> isWrong)
    {
        var wrong = SourceFiles()
            .SelectMany(file => CodeLines(file)
                .Where(line => isWrong(line.Text))
                .Select(line => $"{Path.GetFileName(file)}:{line.Number}: {line.Text.Trim()}"))
            .ToArray();

        Assert.True(wrong.Length == 0, $"{wrong.Length} lines:\n" + string.Join('\n', wrong));
    }

    /// <summary>The lines outside texts of several lines, which hold programs and data in their own style.</summary>
    private static IEnumerable<(int Number, string Text)> CodeLines(string file)
    {
        var insideText = false;
        var number = 0;

        foreach (var line in File.ReadLines(file))
        {
            number++;

            if (!insideText)
            {
                yield return (number, line);
            }

            if (Regex.Count(line, "\"\"\"") % 2 == 1)
            {
                insideText = !insideText;
            }
        }
    }

    /// <summary>All files but the argument classes, which a script writes.</summary>
    private static IEnumerable<string> SourceFiles() =>
        new[] { TestProjects.Cases, TestProjects.Infrastructure, TestProjects.SelfTests }
            .SelectMany(TestProjects.SourceFiles)
            .Where(file => !file.Contains(@"\Tools\"));
}
