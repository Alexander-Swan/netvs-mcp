using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S18_Web;

/// <summary>Connecting to a browser tab.</summary>
public sealed class ConnectionTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Only the dedicated browser is used; navigation is reported; the tab is left on the home page.</summary>
    [QaCase("S18-001", "Connect, status, navigate, disconnect", Priority.P0, Fixture.Web,
        Tools = "web_connect web_disconnect web_js_execute web_navigate web_status")]
    public Task ConnectStatusNavigateDisconnect() => Run(async test =>
    {
        await test.Browser.Open("${fx.webUrl}");

        await test.Call(
            new WebConnect("${fx.webUrl}", "${run.cdpEndpoint}"),
            expect: "backend=cdp; url contains ${fx.webUrl}; no requestedUrlMatched=false (the precondition tab was "
                + "found)",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.metadata.url ~ ${fx.webUrl}",
                "value.metadata.requestedUrlMatched != false"
            ]);

        await test.Call(
            new WebJsExecute("window.__qaStale = true; 'marked'"),
            expect: "'marked' (the current document is now stale)",
            check: ["ok", "value.text == marked"]);

        await test.Call(
            new WebNavigate("${fx.webUrl}"),
            expect: "navigation to ${fx.webUrl} requested",
            check: ["ok", "value.success == true", "value.metadata.url == ${fx.webUrl}"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntilReady()),
            expect: "'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the "
                + "navigation destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebStatus(),
            expect: "connected=true; backend=cdp; target=${run.cdpEndpoint}; url=${fx.webUrl}",
            check:
            [
                "ok",
                "value.text ~ connected=true",
                "value.text ~ backend=cdp",
                "value.text ~ target=${run.cdpEndpoint}",
                "value.text ~ url=${fx.webUrl};"
            ]);

        await test.Call(
            new WebJsExecute("window.__qaStale = true; 'marked'"),
            expect: "'marked'",
            check: ["ok", "value.text == marked"]);

        await test.Call(
            new WebNavigate("${fx.webUrl}page2"),
            expect: "navigation requested",
            check: ["ok", "value.metadata.url == ${fx.webUrl}page2"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntil("location.pathname === '/page2'")),
            expect: "'ready' (page2 loaded) within 15 s; if it fails only because the navigation destroyed the page "
                + "context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebStatus(),
            expect: "url=${fx.webUrl}page2",
            check: ["ok", "value.text ~ url=${fx.webUrl}page2;"]);

        await test.Call(
            new WebJsExecute("window.__qaStale = true; 'marked'"),
            expect: "'marked' (the current document is now stale)",
            check: ["ok", "value.text == marked"]);

        await test.Call(
            new WebNavigate("${fx.webUrl}"),
            expect: "navigation to ${fx.webUrl} requested",
            check: ["ok", "value.success == true", "value.metadata.url == ${fx.webUrl}"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntilReady()),
            expect: "'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the "
                + "navigation destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebDisconnect(),
            expect: "success",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new WebStatus(),
            expect: "connected=False; backend=browser-shell-uia; target and url empty",
            check:
            [
                "ok",
                "value.text ~ connected=False",
                "value.text ~ backend=browser-shell-uia",
                "value.text =~ target=; url=$"
            ]);
    });

    /// <summary>
    /// A missed url is reported as requestedUrlMatched=false with the tab actually used; nothing navigates; a later
    /// connect to a matching tab works.
    /// </summary>
    [QaCase("S18-004", "No matching tab, fallback, reconnect", Priority.P1, Fixture.Web,
        Tools = "web_connect web_disconnect web_js_execute web_navigate web_status")]
    public Task NoMatchingTabFallbackReconnect() => Run(async test =>
    {
        await test.Browser.NoteTabs("http://127.0.0.1:1/none");

        await test.Call(
            new WebConnect("http://127.0.0.1:1/none", "${run.cdpEndpoint}"),
            expect: "success, backend=cdp, requestedUrlMatched=false; text says no open browser tab matches "
                + "'http://127.0.0.1:1/none', names the tab it connected to and suggests web_navigate; url is one of "
                + "the noted page tabs, never the requested one",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.metadata.requestedUrlMatched == false",
                "value.text ~ No open browser tab matches 'http://127.0.0.1:1/none'",
                "value.text ~ connected to '${fallbackUrl}'",
                "value.text ~ web_navigate",
                "value.metadata.url in ${_tabsBefore}",
                "value.metadata.url !~ http://127.0.0.1:1/none"],
            capture: ["fallbackUrl"]);

        await test.Call(
            new WebStatus(),
            expect: "connected=true; backend=cdp; target=${run.cdpEndpoint}; url is that fallback tab's url, not "
                + "http://127.0.0.1:1/none",
            check:
            [
                "ok",
                "value.text ~ connected=true",
                "value.text ~ backend=cdp",
                "value.text ~ target=${run.cdpEndpoint}",
                "value.text ~ url=${fallbackUrl};",
                "value.text !~ http://127.0.0.1:1/none"]);

        await test.Browser.TabsAreUnchanged();

        await test.Call(
            new WebDisconnect(),
            expect: "success",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new WebStatus(),
            expect: "connected=False; backend=browser-shell-uia; target and url empty",
            check:
            [
                "ok",
                "value.text ~ connected=False",
                "value.text ~ backend=browser-shell-uia",
                "value.text =~ target=; url=$"
            ]);

        await test.Browser.Open("${fx.webUrl}");

        await test.Call(
            new WebConnect("${fx.webUrl}", "${run.cdpEndpoint}"),
            expect: "backend=cdp; url contains ${fx.webUrl}; no requestedUrlMatched=false (the precondition tab was "
                + "found)",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.metadata.url ~ ${fx.webUrl}",
                "value.metadata.requestedUrlMatched != false"
            ]);

        await test.Call(
            new WebJsExecute("window.__qaStale = true; 'marked'"),
            expect: "'marked' (the current document is now stale)",
            check: ["ok", "value.text == marked"]);

        await test.Call(
            new WebNavigate("${fx.webUrl}"),
            expect: "navigation to ${fx.webUrl} requested",
            check: ["ok", "value.success == true", "value.metadata.url == ${fx.webUrl}"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntilReady()),
            expect: "'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the "
                + "navigation destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebDisconnect(),
            expect: "success",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new WebStatus(),
            expect: "connected=False; backend=browser-shell-uia; target and url empty",
            check:
            [
                "ok",
                "value.text ~ connected=False",
                "value.text ~ backend=browser-shell-uia",
                "value.text =~ target=; url=$"
            ]);
    });

    /// <summary>requestedUrlMatched=false with the tab actually used and a web_navigate hint.</summary>
    /// <remarks>Verified by: Response text and metadata; /json/list.</remarks>
    [QaCase("REG-022", "web_connect with no matching tab", Priority.P0, Fixture.Web,
        Tools = "web_connect web_disconnect web_status", VerifiedBy = typeof(RecordedFactsCheck), Suite = "S18")]
    public Task WebConnectWithNoMatchingTab() => Run(async test =>
    {
        await test.Browser.NoteTabs("http://127.0.0.1:1/none");

        await test.Call(
            new WebConnect("http://127.0.0.1:1/none", "${run.cdpEndpoint}"),
            expect: "success, backend=cdp, requestedUrlMatched=false; text says no open browser tab matches "
                + "'http://127.0.0.1:1/none', names the tab it connected to and suggests web_navigate; url is one of "
                + "the noted page tabs, never the requested one",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.metadata.requestedUrlMatched == false",
                "value.text ~ No open browser tab matches 'http://127.0.0.1:1/none'",
                "value.text ~ connected to '${fallbackUrl}'",
                "value.text ~ web_navigate",
                "value.metadata.url in ${_tabsBefore}",
                "value.metadata.url !~ http://127.0.0.1:1/none"],
            capture: ["fallbackUrl"]);

        await test.Call(
            new WebStatus(),
            expect: "connected=true; backend=cdp; target=${run.cdpEndpoint}; url is that fallback tab's url, not "
                + "http://127.0.0.1:1/none",
            check:
            [
                "ok",
                "value.text ~ connected=true",
                "value.text ~ backend=cdp",
                "value.text ~ target=${run.cdpEndpoint}",
                "value.text ~ url=${fallbackUrl};",
                "value.text !~ http://127.0.0.1:1/none"]);

        await test.Browser.TabsAreUnchanged();

        await test.Call(
            new WebDisconnect(),
            expect: "success",
            check: ["ok", "value.success == true"]);

        await test.Call(
            new WebStatus(),
            expect: "connected=False; backend=browser-shell-uia; target and url empty",
            check:
            [
                "ok",
                "value.text ~ connected=False",
                "value.text ~ backend=browser-shell-uia",
                "value.text =~ target=; url=$"
            ]);
    });
}
