namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>
/// The web fixtures in the run's own browser. Tabs are read from the browser itself, not through the tools.
/// </summary>
internal sealed class BrowserSteps(TestCase test)
{
    private string[] _tabs = [];

    /// <summary>Starts the application behind the URL and shows it in the run's browser.</summary>
    public Task Open(string url) =>
        test.Step(
            "the dedicated CDP browser of this run (RUNBOOK §4) is listening on ${run.cdpEndpoint} and has a tab "
                + "whose url contains " + url
                + "; open one there if missing. Never use the user's own browser",
            async () =>
            {
                var address = test.Resolve(url);
                var tabs = await test.Run.Web.OpenAsync(address);

                return new Observation(new { tabs }, tabs.Any(tab => tab.Contains(address)));
            });

    public Task NoteTabs(string absent) =>
        test.Step(
            "the dedicated CDP browser of this run is listening on ${run.cdpEndpoint}; note the urls of its page tabs "
                + "(GET ${run.cdpEndpoint}/json/list). None contains "
                + absent,
            async () =>
            {
                _tabs = await test.Run.Web.TabsAsync();
                test.Values["_tabsBefore"] = _tabs.Cast<object?>().ToList();

                return new Observation(new { tabs = _tabs }, !_tabs.Any(tab => tab.Contains(absent)));
            });

    public Task TabsAreUnchanged() =>
        test.Step("the fallback tab was not navigated: its url in /json/list is unchanged", async () =>
        {
            var tabs = await test.Run.Web.TabsAsync();

            return new Observation(new { tabs }, tabs.SequenceEqual(_tabs));
        });
}
