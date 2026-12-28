using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S03_Status;

/// <summary>What a usage summary says about its own filters. In the main solution.</summary>
public sealed class UsageFilterTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S03-C003", "Usage summary: the reply repeats its filters", Priority.P2, Fixture.Console,
        Tools = "vs_get_usage_summary")]
    public Task TheReplyRepeatsItsFilters() => Contract(async test =>
    {
        var filtered = await test.Ok(new VsGetUsageSummary(toolName: "vs_ping", category: "Read"));

        test.Check(filtered.GetString("toolName") == "vs_ping", "The reply names the tool it counted.");
        test.Check(filtered.GetString("category") == "Read", "The reply names the category it counted.");

        var all = await test.Ok(new VsGetUsageSummary());
        test.Check(all.GetString("toolName") is null, "Without a filter the reply names no tool.");
    });
}
