using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S18_Web;

/// <summary>The page, its console and its network traffic.</summary>
public sealed class PageTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>DOM state matches each action.</summary>
    /// <remarks>Verified by: JS read of the fixture's counter; the console lines the fixture writes.</remarks>
    [QaCase("S18-002", "DOM, query, click, value, JS", Priority.P0, Fixture.Web,
        Tools = "web_connect web_console web_disconnect web_dom_get web_dom_query web_element_click "
            + "web_element_set_value web_js_execute web_navigate web_status",
        VerifiedBy = typeof(PageStateCheck))]
    public Task DOMQueryClickValueJS() => Run(async test =>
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
            new WebDomGet(),
            expect: """backend=cdp; the live home page html: has id="counter" and the status text ready""",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.text ~ id=\"counter\"",
                """value.text =~ id="status"[^>]*>ready<"""
            ]);

        await test.Call(
            new WebDomQuery("#counter"),
            expect: """matchCount=1; <span id="counter">0</span>""",
            check: ["ok", "value.metadata.matchCount == 1", """value.text == <span id="counter">0</span>"""]);

        await test.Call(
            new WebElementClick("#increment"),
            expect: "true (the element was found and clicked)",
            check: ["ok", "value.text == true"]);

        await test.Call(
            new WebElementSetValue("#name", "QA"),
            expect: "true (value set; input and change dispatched)",
            check: ["ok", "value.text == true"]);

        await test.Call(
            new WebJsExecute("[document.querySelector('#counter').textContent, document.querySelector('#name').value]"),
            expect: """["1","QA"]""",
            check: ["ok", """value.text == ["1","QA"]"""]);

        await test.Call(
            new WebConsole(),
            expect: "has `log: qa-increment 1` and `log: qa-name QA`",
            check: ["ok", "value.text ~ log: qa-increment 1", "value.text ~ log: qa-name QA"]);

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

    /// <summary>Captures include the fixture's known log and request.</summary>
    /// <remarks>Verified by: /api/stats ping count rose by one.</remarks>
    [QaCase("S18-003", "Console, network, screenshot", Priority.P1, Fixture.Web,
        Tools = "web_connect web_console web_disconnect web_js_execute web_navigate web_network web_screenshot "
            + "web_status",
        VerifiedBy = typeof(ServerRequestsCheck))]
    public Task ConsoleNetworkScreenshot() => Run(async test =>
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
            new WebConsole(),
            expect: "has `log: qa-web-ready` from the reload",
            check: ["ok", @"value.text =~ log: qa-web-ready\s*$"]);

        await test.Call(
            new WebNetwork(),
            expect: "has `Network.requestWillBeSent: GET ${fx.webUrl}api/ping` and `Network.responseReceived: 200 "
                + "${fx.webUrl}api/ping`",
            check:
            [
                "ok",
                "value.text ~ Network.requestWillBeSent: GET ${fx.webUrl}api/ping",
                "value.text ~ Network.responseReceived: 200 ${fx.webUrl}api/ping"
            ]);

        await test.Call(
            new WebScreenshot(),
            expect: "PNG image of the home page",
            check: ["ok", "value.text =~ ^iVBORw0KGgo", "#value.text > 1000"]);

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
