using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S05_Navigation;

/// <summary>What a search says about matches and folders it left out. In the contract solution.</summary>
public sealed class SearchLimitContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S05-C004", "Documents: a limited search with a line anchor reports the matches it left out",
        Priority.P1, Fixture.Contracts, Tools = "find_in_files")]
    public Task ALineAnchorReportsTheMatchesLeftOut() => Contract(async test =>
    {
        var folder = await FolderAsync(
            test,
            ("A.txt", "needle one\r\n"),
            ("B.txt", "first line\r\nneedle two\r\nlast line\r\n"));

        foreach (var query in new[] { "^needle", "(one|two)$" })
        {
            var all = await test.Ok(new FindInFiles(query, rootPath: folder, useRegex: true));
            test.Check(MatchesOf(all).Count == 2, $"{query} does not find both lines.");

            var limited = await test.Ok(new FindInFiles(query, rootPath: folder, useRegex: true, maxResults: 1));

            test.Check(
                limited.IsTrue("truncated"),
                $"{query} does not report that a match was left out: {Json.Write(limited)}");
        }
    });

    [QaCase("S05-C005", "Documents: a limited search keeps its matches whatever the next file holds",
        Priority.P1, Fixture.Contracts, Tools = "find_in_files")]
    public Task ALimitedSearchKeepsItsMatches() => Contract(async test =>
    {
        // Every line is short, but the pattern is slow on the whole text at once.
        var folder = await FolderAsync(
            test,
            ("A.txt", "needle\r\n"),
            ("B.txt", string.Concat(Enumerable.Repeat(" \r\n", 40_000))));

        const string Query = @"\s*\s*needle";
        var all = await test.Ok(new FindInFiles(Query, rootPath: folder, useRegex: true));
        test.Check(MatchesOf(all).Count == 1, "The search without a limit does not find the line.");

        var limited = await test.Try(new FindInFiles(Query, rootPath: folder, useRegex: true, maxResults: 1));

        test.Check(
            limited.Succeeded && MatchesOf(limited.Value).Count == 1,
            $"The search with a limit lost its match: {limited.Short()}");
    });

    [QaCase("S05-C006", "Documents: a folder that cannot be read does not end the search",
        Priority.P1, Fixture.Contracts, Tools = "find_in_files")]
    public Task AnUnreadableFolderDoesNotEndTheSearch() => Contract(async test =>
    {
        var folder = await FolderAsync(test, ("A.txt", "needle\r\n"), (@"Closed\B.txt", "needle\r\n"));
        var closed = Path.Combine(folder, "Closed");
        var user = $"{Environment.UserDomainName}\\{Environment.UserName}";
        await IcaclsAsync(closed, "/deny", $"{user}:(RD)");

        try
        {
            var reply = await test.Try(new FindInFiles("needle", rootPath: folder));

            test.Check(
                reply.Succeeded && MatchesOf(reply.Value).Count == 1,
                $"The search does not return the match it could read: {reply.Short()}");
        }
        finally
        {
            await IcaclsAsync(closed, "/remove:d", user);
        }
    });

    /// <summary>A reply with nothing but matches is the list itself.</summary>
    private static List<object?> MatchesOf(object? reply) =>
        reply is List<object?> list ? list : reply.Items("matches");

    private static async Task IcaclsAsync(string folder, params string[] arguments)
    {
        var result =
            await ProcessRunner.RunAsync("icacls", [folder, .. arguments], folder, TimeSpan.FromSeconds(20));

        if (result.ExitCode != 0)
        {
            throw new BlockedException("The access rights could not be changed: " + result.Output);
        }
    }

    /// <summary>Cleanup removes files the fixture does not have.</summary>
    private static async Task<string> FolderAsync(ContractSteps test, params (string Name, string Text)[] files)
    {
        var folder = test.PathOf("Search");

        foreach (var (name, text) in files)
        {
            var path = Path.Combine(folder, name);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            await File.WriteAllTextAsync(path, text);
        }

        return folder;
    }
}
