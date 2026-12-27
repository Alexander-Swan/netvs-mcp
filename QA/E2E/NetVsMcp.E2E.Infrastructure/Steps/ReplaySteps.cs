using System.Security.Cryptography;

namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>Repeats the case's last read, to follow pages to their end or to see how repeated reads behave.</summary>
internal sealed partial class ReplaySteps(TestCase test)
{
    private const int KeptIds = 4096;

    private long _lastId;

    [GeneratedRegex("(?m)^id=ui-(\\d{6}); .*?automationId=\"([^\"]*)\"")]
    private static partial Regex ElementLine();

    [GeneratedRegex(@"\A\[\d+\]\z")]
    private static partial Regex ElementName();

    // --- document text

    public async Task<Observation> ReadAllTextPages()
    {
        for (var calls = 0; calls < 50
            && test.LastCall.Reply.Value is var page
            && page.IsTrue("truncated")
            && page.Get("nextLine") is { } line; calls++)
        {
            await RepeatAsync(new() { ["startLine"] = line, ["startColumn"] = page.Get("nextColumn") ?? 1L });
        }

        var pages = TextPages();

        return new Observation(
            new
            {
                pages = pages.Count,
                lastHasNext = test.LastCall.Reply.Value.Get("nextLine") is not null,
                maxPageUtf16 = pages.Max(text => text.Length)
            });
    }

    public Task<Observation> PagesEqualFile(string path)
    {
        var text = string.Concat(TextPages());
        var lines = text.Split('\n');
        var count = lines.Length - 1;
        var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

        return Task.FromResult(new Observation(new
        {
            lines = count,
            ordered = lines
                .Take(count)
                .Select((line, i) => line == $"line {i + 1:D5} of {count:D5}")
                .All(same => same),
            endsWithNewline = lines[^1].Length == 0,
            shaMatches = hash.Equals(
                FixtureFiles.Hash(test.Run.Files.PathOf(path)),
                StringComparison.OrdinalIgnoreCase),
        }));
    }

    // --- debugger children

    /// <summary>The last two pages together hold the first elements, whose values count from 1.</summary>
    public Task<Observation> TwoPagesAreComplete(int count)
    {
        var elements = test.Calls
            .Where(call => call.Tool == "debug_expand")
            .TakeLast(2)
            .SelectMany(call => Elements(call.Reply))
            .Select(entry => $"{entry.Name}={JsonValue.Text(entry.Value)}")
            .ToList();

        return Task.FromResult(
            new Observation(
                new
                {
                    ok = elements.SequenceEqual(Enumerable.Range(0, count).Select(i => $"[{i}]={i + 1}")),
                    elements
                }));
    }

    /// <summary>
    /// Which elements of a large collection are read. The first and the last thousand and a part of the middle show the
    /// paging; every page of 100 costs almost a second, so reading all of them takes the long option.
    /// </summary>
    private static (int From, int To)[] PagedRanges(int count) => RunSettings.LongEnabled
        ? [(0, count)]
        : [(0, 1_000), (count / 2, count / 2 + 200), (count - 1_000, count)];

    /// <summary>Goes on after the pages the case has read itself.</summary>
    public async Task<Observation> ExpandPages(int count, int pageSize)
    {
        var calls = 0;

        foreach (var (from, to) in PagedRanges(count))
        {
            var next = from == 0 ? Expanded(test.LastCall.Reply).NextOffset : from;

            // After the last element comes a page with the other members, such as Raw View.
            while (calls < 600 && next is { } offset && (offset < to || to == count))
            {
                await RepeatAsync(new()
                {
                    ["childOffset"] = offset,
                    ["maxChildren"] = to == count ? pageSize : Math.Min(pageSize, to - offset),
                });

                calls++;
                next = Expanded(test.LastCall.Reply).NextOffset;
            }
        }

        var last = Expanded(test.LastCall.Reply);

        return new Observation(new { moreCalls = calls }, last.Members.Any() && last.NextOffset is null);
    }

    /// <summary>
    /// The pages together hold every element of the ranges once and in order. A page starts at a multiple of its size
    /// unless a time budget cut the one before.
    /// </summary>
    public Task<Observation> PagesAreComplete(int count, int pageSize)
    {
        var seen = new List<int>();
        bool boundaries = true, values = true, cut = false;

        foreach (var call in test.Calls.Where(candidate => candidate.Tool == "debug_expand"))
        {
            var elements = Elements(call.Reply).ToList();

            var indexes = elements
                .Select(element => int.Parse(element.Name.Trim('[', ']'), CultureInfo.InvariantCulture))
                .ToList();

            boundaries &= indexes.Count == 0 || indexes[0] % pageSize == 0 || cut;
            values &= elements.Zip(indexes).All(pair => JsonValue.Text(pair.First.Value) == $"{pair.Second}");
            cut |= Expanded(call.Reply).TruncationReason?.Contains("timeBudget") == true;
            seen.AddRange(indexes);
        }

        var ordered = seen.SequenceEqual(PagedRanges(count)
            .SelectMany(range => Enumerable.Range(range.From, range.To - range.From)));

        return Task.FromResult(
            new Observation(
                new { elements = seen.Count, ordered, values, boundaries },
                ordered && values && boundaries));
    }

    // --- element IDs

    /// <summary>
    /// Repeats a lookup until older element IDs must have been dropped. Keeps the newest ID, the oldest one still valid
    /// and the one before it, with the elements they were given for.
    /// </summary>
    public async Task<Observation> RepeatLookups(int times, int idsPerCall)
    {
        var ids = ElementIds(test.LastCall.Reply);

        for (var i = 0; i < times; i++)
        {
            ids.AddRange(ElementIds(await RepeatAsync([])));
        }

        var consecutive = ids.Zip(ids.Skip(1)).All(pair => pair.Second.Number == pair.First.Number + 1);

        if (ids.Count != idsPerCall * (times + 1) || !consecutive)
        {
            return new Observation(new { ids = ids.Count, consecutive }, false);
        }

        _lastId = ids[^1].Number;
        test.Values["lastId"] = Name(_lastId);
        test.Values["lastAutomationId"] = ids[^1].AutomationId;
        test.Values["keptId"] = Name(_lastId - KeptIds + 1);
        test.Values["keptAutomationId"] = ids.First(id => id.Number == _lastId - KeptIds + 1).AutomationId;
        test.Values["evictedId"] = Name(_lastId - KeptIds);

        return new Observation(
            new
            {
                ids = ids.Count,
                last = test.Values["lastId"],
                kept = test.Values["keptId"],
                evicted = test.Values["evictedId"]
            },
            true);

        static string Name(long number) => $"ui-{number:D6}";
    }

    /// <summary>
    /// More rounds of the case's first lookup. Records how much memory Visual Studio holds before and after.
    /// </summary>
    public async Task<Observation> LookupRounds(int rounds, int perRound)
    {
        var arguments = test.Calls.First(call => call.Tool == "ui_find_elements").Arguments;
        var before = PrivateBytes();
        var ids = new List<long>();

        for (var i = 0; i < rounds * perRound; i++)
        {
            var reply = await test.Client.CallAsync("ui_find_elements", arguments);
            ids.AddRange(ElementIds(reply).Select(id => id.Number));
        }

        var increasing =
            ids.Count > 0 && ids[0] > _lastId && ids.Zip(ids.Skip(1)).All(pair => pair.Second == pair.First + 1);

        return new Observation(
            new { ids = ids.Count, increasing, privateBytesBefore = before, privateBytesAfter = PrivateBytes() },
            increasing);

        long PrivateBytes()
        {
            using var process = Process.GetProcessById(test.Run.Main.Identity.Id);

            return process.PrivateMemorySize64;
        }
    }

    // --- helpers

    private async Task<ToolReply> RepeatAsync(Dictionary<string, object?> changes)
    {
        var last = test.LastCall;
        var arguments = new Dictionary<string, object?>(last.Arguments);

        foreach (var (name, value) in changes)
        {
            arguments[name] = value;
        }

        var reply = await test.Client.CallAsync(last.Tool, arguments);
        reply.Require($"repeated {last.Tool}");
        test.Calls.Add(new CompletedCall(last.Tool, arguments, reply));

        return reply;
    }

    private List<string> TextPages() => [.. test.Calls
        .Where(call => call.Tool == "document_read")
        .Select(call => call.Reply.Value.GetString("text") ?? "")];

    private static ExpandedValue Expanded(ToolReply reply) => new(reply.Value);

    /// <summary>Only real elements; members such as Raw View or Count do not count.</summary>
    private static IEnumerable<(string Name, object? Value)> Elements(ToolReply reply) =>
        Expanded(reply).Members.Where(member => ElementName().IsMatch(member.Name));

    private static List<(long Number, string AutomationId)> ElementIds(ToolReply reply) =>
        [.. ElementLine().Matches(reply.Value.GetString("text") ?? "").Select(match =>
            (long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture), match.Groups[2].Value))];
}
