using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S18_Web;

/// <summary>Blazor components on the server and in the browser.</summary>
public sealed class BlazorTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>State changes match the component.</summary>
    /// <remarks>Verified by: #count and #echo read in the page.</remarks>
    [QaCase("S18-005", "Blazor server", Priority.P0, Fixture.Blazor,
        Tools = "web_blazor_get_components web_blazor_get_state web_blazor_inspect web_blazor_inspect_circuit "
            + "web_blazor_inspect_wasm web_blazor_trigger_event web_blazor_wait_ready web_connect web_disconnect "
            + "web_element_set_value web_js_execute web_navigate web_status",
        VerifiedBy = typeof(PageStateCheck))]
    public Task BlazorServer() => Run(async test =>
    {
        await test.Browser.Open("${fx.serverUrl}");

        await test.Call(
            new WebConnect("${fx.serverUrl}", "${run.cdpEndpoint}"),
            expect: "backend=cdp; url contains ${fx.serverUrl}; no requestedUrlMatched=false (the precondition tab "
                + "was found)",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.metadata.url ~ ${fx.serverUrl}",
                "value.metadata.requestedUrlMatched != false"
            ]);

        await test.Call(
            new WebJsExecute("window.__qaStale = true; 'marked'"),
            expect: "'marked' (the current document is now stale)",
            check: ["ok", "value.text == marked"]);

        await test.Call(
            new WebNavigate("${fx.serverUrl}"),
            expect: "navigation to ${fx.serverUrl} requested",
            check: ["ok", "value.success == true", "value.metadata.url == ${fx.serverUrl}"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntilInteractive()),
            expect: "'ready' (${fx.serverUrl} loaded and initialized) within 15 s; if it fails only because the "
                + "navigation destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebBlazorWaitReady(timeoutMilliseconds: 10000),
            expect: "ready=true; timedOut=false",
            check: ["ok", "value.text.ready == true", "value.text.timedOut == false"]);

        await test.Call(
            new WebBlazorGetComponents(),
            expect: "componentMarkerCount and commentMarkerCount are numbers",
            check: ["ok", "value.text.componentMarkerCount >= 0", "value.text.commentMarkerCount >= 0"]);

        await test.Call(
            new WebBlazorGetState(),
            expect: """found=true; tagName body; dataAttributes has data-qa-interactive "true"; statuses has """
                + """{tagName p, text "Count: 0"}; controls has {id name, value ""}""",
            check:
            [
                "ok",
                "value.text.found == true",
                "value.text.tagName == body",
                "value.text.dataAttributes ~ data-qa-interactive",
                """value.text.statuses has {"tagName":"p","text":"Count: 0"}""",
                """value.text.controls has {"id":"name","value":""}"""]);

        await test.Call(
            new WebBlazorTriggerEvent("#increment", "click"),
            expect: "found=true; dispatched=true; eventName click",
            check:
            [
                "ok",
                "value.text.found == true",
                "value.text.dispatched == true",
                "value.text.eventName == click"
            ]);

        await test.Call(
            new WebJsExecute(
                PageScripts.WaitUntil("document.getElementById('count')?.textContent === '1'", milliseconds: 10_000)),
            expect: "'ready' (the server re-rendered #count) within 10 s; if it fails only because the navigation "
                + "destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebElementSetValue("#name", "QA"),
            expect: "true",
            check: ["ok", "value.text == true"]);

        await test.Call(
            new WebJsExecute(
                PageScripts.WaitUntil("document.getElementById('echo')?.textContent === 'QA'", milliseconds: 10_000)),
            expect: "'ready' (#echo shows the bound value) within 10 s; if it fails only because the navigation "
                + "destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebBlazorGetState(),
            expect: """statuses has {text "Count: 1"}; controls has {id name, value "QA"}""",
            check:
            [
                "ok",
                """value.text.statuses has {"text":"Count: 1"}""",
                """value.text.controls has {"id":"name","value":"QA"}"""
            ]);

        await test.Call(
            new WebBlazorInspect(),
            expect: "detected=true; hostingModel=server",
            check: ["ok", "value.text.detected == true", "value.text.hostingModel == server"]);

        await test.Call(
            new WebBlazorInspectCircuit(),
            expect: "detected=true; blazorEndpointResourceCount >= 1 (the /_blazor connection)",
            check: ["ok", "value.text.detected == true", "value.text.blazorEndpointResourceCount >= 1"]);

        await test.Call(
            new WebBlazorInspectWasm(),
            expect: "detected=false: no WebAssembly resources on a server page",
            check: ["ok", "value.text.detected == false", "value.text.wasmResourceCount == 0"]);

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

    /// <summary>WASM and auto pages are detected with their loaded runtime and respond to events.</summary>
    /// <remarks>Verified by: #count read in the page.</remarks>
    [QaCase("S18-006", "Blazor WASM and auto", Priority.P1, Fixture.Blazor,
        Tools = "web_blazor_inspect web_blazor_inspect_wasm web_blazor_trigger_event web_blazor_wait_ready "
            + "web_connect web_disconnect web_js_execute web_navigate web_status",
        VerifiedBy = typeof(PageStateCheck))]
    public Task BlazorWASMAndAuto() => Run(async test =>
    {
        await test.Browser.Open("${fx.wasmUrl}");

        await test.Call(
            new WebConnect("${fx.wasmUrl}", "${run.cdpEndpoint}"),
            expect: "backend=cdp; url contains ${fx.wasmUrl}; no requestedUrlMatched=false (the precondition tab was "
                + "found)",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.metadata.url ~ ${fx.wasmUrl}",
                "value.metadata.requestedUrlMatched != false"
            ]);

        await test.Call(
            new WebJsExecute("window.__qaStale = true; 'marked'"),
            expect: "'marked' (the current document is now stale)",
            check: ["ok", "value.text == marked"]);

        await test.Call(
            new WebNavigate("${fx.wasmUrl}"),
            expect: "navigation to ${fx.wasmUrl} requested",
            check: ["ok", "value.success == true", "value.metadata.url == ${fx.wasmUrl}"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntilInteractive()),
            expect: "'ready' (${fx.wasmUrl} loaded and initialized) within 15 s; if it fails only because the "
                + "navigation destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebBlazorWaitReady(timeoutMilliseconds: 10000),
            expect: "ready=true; timedOut=false",
            check: ["ok", "value.text.ready == true", "value.text.timedOut == false"]);

        await test.Call(
            new WebBlazorInspect(),
            expect: "detected=true; hostingModel=webassembly",
            check: ["ok", "value.text.detected == true", "value.text.hostingModel == webassembly"]);

        await test.Call(
            new WebBlazorInspectWasm(),
            expect: "detected=true; wasmResourceCount >= 1",
            check: ["ok", "value.text.detected == true", "value.text.wasmResourceCount >= 1"]);

        await test.Call(
            new WebBlazorTriggerEvent("#increment", "click"),
            expect: "found=true; dispatched=true",
            check: ["ok", "value.text.found == true", "value.text.dispatched == true"]);

        await test.Call(
            new WebJsExecute(
                PageScripts.WaitUntil("document.getElementById('count')?.textContent === '1'", milliseconds: 10_000)),
            expect: "'ready' (#count is 1) within 10 s; if it fails only because the navigation destroyed the page "
                + "context, run it again (at most 3 times)",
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

        await test.Browser.Open("${fx.autoUrl}");

        await test.Call(
            new WebConnect("${fx.autoUrl}", "${run.cdpEndpoint}"),
            expect: "backend=cdp; url contains ${fx.autoUrl}; no requestedUrlMatched=false (the precondition tab was "
                + "found)",
            check:
            [
                "ok",
                "value.metadata.backend == cdp",
                "value.metadata.url ~ ${fx.autoUrl}",
                "value.metadata.requestedUrlMatched != false"
            ]);

        await test.Call(
            new WebJsExecute("window.__qaStale = true; 'marked'"),
            expect: "'marked' (the current document is now stale)",
            check: ["ok", "value.text == marked"]);

        await test.Call(
            new WebNavigate("${fx.autoUrl}"),
            expect: "navigation to ${fx.autoUrl} requested",
            check: ["ok", "value.success == true", "value.metadata.url == ${fx.autoUrl}"]);

        await test.Call(
            new WebJsExecute(PageScripts.WaitUntilInteractive()),
            expect: "'ready' (${fx.autoUrl} loaded and initialized) within 15 s; if it fails only because the "
                + "navigation destroyed the page context, run it again (at most 3 times)",
            check: ["ok", "value.text == ready"]);

        await test.Call(
            new WebBlazorWaitReady(timeoutMilliseconds: 10000),
            expect: "ready=true; timedOut=false",
            check: ["ok", "value.text.ready == true", "value.text.timedOut == false"]);

        await test.Call(
            new WebBlazorInspect(),
            expect: "detected=true; hostingModel is server or webassembly, whichever runtime the page has loaded (the "
                + "tool has no 'auto' value)",
            check: ["ok", "value.text.detected == true", """value.text.hostingModel in ["server","webassembly"]"""]);

        await test.Call(
            new WebBlazorTriggerEvent("#increment", "click"),
            expect: "found=true; dispatched=true",
            check: ["ok", "value.text.found == true", "value.text.dispatched == true"]);

        await test.Call(
            new WebJsExecute(
                PageScripts.WaitUntil("document.getElementById('count')?.textContent === '1'", milliseconds: 10_000)),
            expect: "'ready' (#count is 1) within 10 s; if it fails only because the navigation destroyed the page "
                + "context, run it again (at most 3 times)",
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
}
