using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>
/// The help lists exactly the tools the two endpoints offer, and its filters agree with its own full list.
/// </summary>
internal sealed class HelpInventoryCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var replies = CallsOf("get_help")
            .Select(call => Rows(call.Reply.Value))
            .ToArray();

        var (full, compact, query, sessionless) = (replies[0], replies[1], replies[2], replies[3]);
        var tools = Test.Client.Inventory.Tools;

        Require(
            full.Keys.ToHashSet().SetEquals(tools.Keys),
            "the help and the endpoints differ: "
                + string.Join(", ", full.Keys.Except(tools.Keys).Concat(tools.Keys.Except(full.Keys))));

        Require(
            full.All(pair => pair.Value.GetString("mcpEndpointPath") == (tools[pair.Key].IsWeb ? "/mcp-wu" : "/mcp")),
            "a tool is listed for the wrong endpoint");

        Require(
            full.Values.All(record => !string.IsNullOrWhiteSpace(record.GetString("description"))),
            "a tool has no description");

        Require(
            compact.Keys.ToHashSet().SetEquals(full.Keys)
                && compact.Values.All(record => record.GetString("description") == ""),
            "the compact list is not the full list without descriptions");

        Require(
            query.Count > 0
                && query.Count < full.Count
                && query.All(pair => (pair.Key + " " + pair.Value.GetString("description")).Contains(
                    "tracepoint",
                    StringComparison.OrdinalIgnoreCase)),
            "the query returned unrelated tools");

        var expected = full
            .Where(pair => pair.Value.Get("requiresVisualStudioSession") is false)
            .Select(pair => pair.Key)
            .ToHashSet();

        Require(
            expected.Count > 0
                && expected.SetEquals(sessionless.Keys)
                && sessionless.Values.All(record => record.Get("requiresVisualStudioSession") is false),
            "the session filter disagrees with the full list");

        Proven(new { full = full.Count, query = query.Count, sessionless = sessionless.Count });

        return Task.CompletedTask;
    }

    private static Dictionary<string, object?> Rows(object? reply) =>
        reply.Items("tools").ToDictionary(tool => Require(tool.GetString("name"), "a tool has no name"));
}

/// <summary>Every reference file the debug guide mentions is advertised and loads.</summary>
internal sealed partial class GuideReferencesCheck(TestCase test) : IndependentCheck(test)
{
    private const string Entry = "debug-visual-studio";

    [GeneratedRegex(@"(?i)Guide\s+`([^`]+)`")]
    private static partial Regex OtherGuide();

    [GeneratedRegex(@"`(references/[^`#]+\.md)(?:#[^`]*)?`|\]\(<?(?:\./)?(references/[^\s)>#]+\.md)")]
    private static partial Regex Reference();

    public override async Task Finish()
    {
        var calls = CallsOf("netvs_get_best_practices").ToArray();
        var guides = calls[0].Reply.Value.Items("guides").ToDictionary(entry => entry.GetString("name")!);

        var references = Sources.Normalize(Text(calls[1].Reply.Value)).Split('\n')
            .SelectMany(line =>
        {
            // A table row may name the guide its file belongs to.
            var guide = OtherGuide().Match(line) is { Success: true } other ? other.Groups[1].Value : Entry;

            return Reference().Matches(line).Select(match =>
                (Guide: guide, File: Uri.UnescapeDataString(
                    match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value)));
        })
            .Distinct()
            .ToArray();

        Require(references.Length > 0, "the guide mentions no reference file");

        foreach (var (guide, file) in references)
        {
            Require(!file.Contains(".."), "unsafe reference " + file);

            Require(
                guides.TryGetValue(guide, out var entry)
                    && entry.Items("files").Any(candidate =>
                        candidate.GetString("path") is { } path && (path == file || path == $"{guide}/{file}")),
                $"{guide}/{file} is not advertised");

            var reply = await Read(new NetvsGetBestPractices(guide, file));
            Require(reply.GetString("message")?.Contains(file) == true, $"another file was returned for {file}");
            Proven(new { guide, file, characters = Text(reply).Length });
        }
    }

    private static string Text(object? reply)
    {
        var text = reply.Get("content") as string ?? reply.Get("content").GetString("text");
        Require(!string.IsNullOrWhiteSpace(text), "a guide has no text");

        return text!;
    }
}

/// <summary>A path outside the guides returns nothing of the file it points to.</summary>
internal sealed class NoGuideTraversalCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        var reply = Test.LastCall.Reply;
        Require(reply.Value.Get("content") is null, "content was returned");

        var secret = SharedFile.ReadAllLines(Path.Combine(RunSettings.Repository, "AGENTS.md"))
            .Select(line => line.Trim())
            .Where(line => line.Length >= 40)
            .ToArray();

        // Compare decoded text: JSON escapes would hide a match.
        var decoded = JsonValue.Text(reply.Json);

        Require(
            secret.Length > 0 && !secret.Any(line => decoded.Contains(line) || reply.Text.Contains(line)),
            "a line of AGENTS.md was returned");

        Proven(new { linesCompared = secret.Length });

        return Task.CompletedTask;
    }
}
