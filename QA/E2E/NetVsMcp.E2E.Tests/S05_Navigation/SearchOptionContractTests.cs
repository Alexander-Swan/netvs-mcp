using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>The options of the two text searches. In the contract solution.</summary>
public sealed class SearchOptionContractTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Text =
        "needle one\r\nNeedle two\r\nneedles three\r\nfiller\r\nanother NEEDLE four\r\n";

    [QaCase("S05-C010", "Documents: both searches obey their options", Priority.P1, Fixture.Contracts,
        Tools = "editor_find find_in_files")]
    public Task BothSearchesObeyTheirOptions() => Contract(async test =>
    {
        var folder = test.PathOf("Options");
        var path = Path.Combine(folder, "Options.txt");
        Directory.CreateDirectory(folder);
        await File.WriteAllTextAsync(path, Text);

        var searches = new (string Query, bool MatchCase, bool WholeWord, bool UseRegex, string Found)[]
        {
            ("needle", false, false, false, "one two three four"),
            ("needle", true, false, false, "one three"),
            ("needle", false, true, false, "one two four"),
            ("needle", true, true, false, "one"),
            (@"^needle\w*", false, false, true, "one two three"),
            (@"^Needle\w*", true, false, true, "two"),
            (@"^needle\w*", false, false, false, ""),
        };

        foreach (var (query, matchCase, wholeWord, useRegex, expected) in searches)
        {
            ToolCall[] calls =
            [
                new EditorFind(query, path, matchCase, wholeWord, useRegex, contextLines: 0),
                new FindInFiles(query, folder, "*.txt", matchCase, wholeWord, useRegex, contextLines: 0),
            ];

            foreach (var call in calls)
            {
                var found = Json.Write(MatchesOf(await test.Ok(call)));
                var words = new[] { "one", "two", "three", "four" }.Where(word => found.Contains(" " + word));

                test.Check(
                    string.Join(' ', words) == expected,
                    $"{call.Tool} for {query} (case {matchCase}, word {wholeWord}, regex {useRegex}): {found}");
            }
        }

        ToolCall[] limited =
        [
            new EditorFind("needle", path, maxResults: 2),
            new FindInFiles("needle", folder, maxResults: 2),
        ];

        foreach (var call in limited)
        {
            var reply = await test.Ok(call);

            test.Check(
                MatchesOf(reply).Count == 2 && reply.IsTrue("truncated"),
                $"{call.Tool} does not stop at two matches, or does not say so: {Json.Write(reply)}");
        }

        ToolCall[] inContext =
        [
            new EditorFind("filler", path, contextLines: 1),
            new FindInFiles("filler", folder, contextLines: 1),
        ];

        foreach (var call in inContext)
        {
            var reply = Json.Write(await test.Ok(call));

            test.Check(
                reply.Contains("needles three") && reply.Contains("another NEEDLE four") && !reply.Contains("two"),
                $"{call.Tool} does not show exactly one line on each side: {reply}");
        }
    });

    /// <summary>A reply with nothing but matches is the list itself.</summary>
    private static List<object?> MatchesOf(object? reply) =>
        reply is List<object?> list ? list : reply.Items("matches");
}
