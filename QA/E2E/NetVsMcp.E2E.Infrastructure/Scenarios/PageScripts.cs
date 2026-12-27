namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>Scripts the tests run in a page through <c>web_js_execute</c>.</summary>
internal static class PageScripts
{
    /// <summary>The page of QaWeb has run its own script.</summary>
    public static string WaitUntilReady() => WaitUntil("document.getElementById('status')?.textContent === 'ready'");

    /// <summary>Blazor handles the events of the page.</summary>
    public static string WaitUntilInteractive() => WaitUntil("document.body?.dataset.qaInteractive === 'true'");

    /// <summary>
    /// Answers 'ready' as soon as a new page has loaded and the condition holds, and fails after the time limit. The
    /// page before the navigation carries the mark <c>__qaStale</c>.
    /// </summary>
    public static string WaitUntil(string condition, int milliseconds = 15_000) =>
        "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { "
        + $"if (!window.__qaStale && document.readyState === 'complete' && ({condition})) ok('ready'); "
        + $"else if (Date.now() - t0 > {milliseconds}) "
        + "fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); "
        + "else setTimeout(poll, 100); })(); })";
}
