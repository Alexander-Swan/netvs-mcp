# S18 Web and Blazor (/mcp-wu) — functional cases

Dedicated CDP browser, DOM/JS/console/network, Blazor server/WASM/auto.

7 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S18-001](#s18-001--connect-status-navigate-disconnect) | Connect, status, navigate, disconnect | P0 | positive | FX-WEB |
| [S18-002](#s18-002--dom-query-click-value-js) | DOM, query, click, value, JS | P0 | positive | FX-WEB |
| [S18-003](#s18-003--console-network-screenshot) | Console, network, screenshot | P1 | positive | FX-WEB |
| [S18-004](#s18-004--no-matching-tab-fallback-reconnect) | No matching tab, fallback, reconnect | P1 | negative | FX-WEB |
| [S18-005](#s18-005--blazor-server) | Blazor server | P0 | positive | FX-BLAZOR |
| [S18-006](#s18-006--blazor-wasm-and-auto) | Blazor WASM and auto | P1 | positive | FX-BLAZOR |
| [S18-007](#s18-007--blazor-wasm-is-recognized-without-the-list-of-loaded-files) | Blazor WASM is recognized without the list of loaded files | P1 | positive | FX-BLAZOR |

### S18-001 — Connect, status, navigate, disconnect

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WEB |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint} and has a tab whose url contains ${fx.webUrl}; open one there if missing. Never use the user's own browser |
| 2 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "${fx.webUrl}"}` | backend=cdp; url contains ${fx.webUrl}; no requestedUrlMatched=false (the precondition tab was found) |
| 3 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 4 | `web_navigate` | `{"url": "${fx.webUrl}"}` | navigation to ${fx.webUrl} requested |
| 5 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('status')?.textContent === 'ready')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 6 | `web_status` | — | connected=true; backend=cdp; target=${run.cdpEndpoint}; url=${fx.webUrl} |
| 7 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' |
| 8 | `web_navigate` | `{"url": "${fx.webUrl}page2"}` | navigation requested |
| 9 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (location.pathname === '/page2')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (page2 loaded) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 10 | `web_status` | — | url=${fx.webUrl}page2 |
| 11 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 12 | `web_navigate` | `{"url": "${fx.webUrl}"}` | navigation to ${fx.webUrl} requested |
| 13 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('status')?.textContent === 'ready')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 14 | `web_disconnect` | — | success |
| 15 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |

**Expected result**: Only the dedicated browser is used; navigation is reported; the tab is left on the home page.

### S18-002 — DOM, query, click, value, JS

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WEB |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint} and has a tab whose url contains ${fx.webUrl}; open one there if missing. Never use the user's own browser |
| 2 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "${fx.webUrl}"}` | backend=cdp; url contains ${fx.webUrl}; no requestedUrlMatched=false (the precondition tab was found) |
| 3 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 4 | `web_navigate` | `{"url": "${fx.webUrl}"}` | navigation to ${fx.webUrl} requested |
| 5 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('status')?.textContent === 'ready')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 6 | `web_dom_get` | — | backend=cdp; the live home page html: has id="counter" and the status text ready |
| 7 | `web_dom_query` | `{"selector": "#counter"}` | matchCount=1; <span id="counter">0</span> |
| 8 | `web_element_click` | `{"selector": "#increment"}` | true (the element was found and clicked) |
| 9 | `web_element_set_value` | `{"selector": "#name", "text": "QA"}` | true (value set; input and change dispatched) |
| 10 | `web_js_execute` | `{"text": "[document.querySelector('#counter').textContent, document.querySelector('#name').value]"}` | ["1","QA"] |
| 11 | `web_console` | — | has `log: qa-increment 1` and `log: qa-name QA` |
| 12 | `web_disconnect` | — | success |
| 13 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |

**Expected result**: DOM state matches each action.

**Independent oracle**: JS read of the fixture's counter; the console lines the fixture writes.

### S18-003 — Console, network, screenshot

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WEB |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint} and has a tab whose url contains ${fx.webUrl}; open one there if missing. Never use the user's own browser |
| 2 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "${fx.webUrl}"}` | backend=cdp; url contains ${fx.webUrl}; no requestedUrlMatched=false (the precondition tab was found) |
| 3 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 4 | `web_navigate` | `{"url": "${fx.webUrl}"}` | navigation to ${fx.webUrl} requested |
| 5 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('status')?.textContent === 'ready')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 6 | `web_console` | — | has `log: qa-web-ready` from the reload |
| 7 | `web_network` | — | has `Network.requestWillBeSent: GET ${fx.webUrl}api/ping` and `Network.responseReceived: 200 ${fx.webUrl}api/ping` |
| 8 | `web_screenshot` | — | PNG image of the home page |
| 9 | `web_disconnect` | — | success |
| 10 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |

**Expected result**: Captures include the fixture's known log and request.

**Independent oracle**: /api/stats ping count rose by one.

### S18-004 — No matching tab, fallback, reconnect

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-WEB |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint}; note the urls of its page tabs (GET ${run.cdpEndpoint}/json/list). None contains http://127.0.0.1:1/none |
| 2 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "http://127.0.0.1:1/none"}` | success, backend=cdp, requestedUrlMatched=false; text says no open browser tab matches 'http://127.0.0.1:1/none', names the tab it connected to and suggests web_navigate; url is one of the noted page tabs, never the requested one — capture: fallbackUrl |
| 3 | `web_status` | — | connected=true; backend=cdp; target=${run.cdpEndpoint}; url is that fallback tab's url, not http://127.0.0.1:1/none |
| 4 | fixture action | — | the fallback tab was not navigated: its url in /json/list is unchanged |
| 5 | `web_disconnect` | — | success |
| 6 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |
| 7 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint} and has a tab whose url contains ${fx.webUrl}; open one there if missing. Never use the user's own browser |
| 8 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "${fx.webUrl}"}` | backend=cdp; url contains ${fx.webUrl}; no requestedUrlMatched=false (the precondition tab was found) |
| 9 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 10 | `web_navigate` | `{"url": "${fx.webUrl}"}` | navigation to ${fx.webUrl} requested |
| 11 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('status')?.textContent === 'ready')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 12 | `web_disconnect` | — | success |
| 13 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |

**Expected result**: A missed url is reported as requestedUrlMatched=false with the tab actually used; nothing navigates; a later connect to a matching tab works.

### S18-005 — Blazor server

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-BLAZOR |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint} and has a tab whose url contains ${fx.serverUrl}; open one there if missing. Never use the user's own browser |
| 2 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "${fx.serverUrl}"}` | backend=cdp; url contains ${fx.serverUrl}; no requestedUrlMatched=false (the precondition tab was found) |
| 3 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 4 | `web_navigate` | `{"url": "${fx.serverUrl}"}` | navigation to ${fx.serverUrl} requested |
| 5 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.body?.dataset.qaInteractive === 'true')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.serverUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 6 | `web_blazor_wait_ready` | `{"timeoutMilliseconds": 10000}` | ready=true; timedOut=false |
| 7 | `web_blazor_get_components` | — | componentMarkerCount and commentMarkerCount are numbers |
| 8 | `web_blazor_get_state` | — | found=true; tagName body; dataAttributes has data-qa-interactive "true"; statuses has {tagName p, text "Count: 0"}; controls has {id name, value ""} |
| 9 | `web_blazor_trigger_event` | `{"selector": "#increment", "eventName": "click"}` | found=true; dispatched=true; eventName click |
| 10 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('count')?.textContent === '1')) ok('ready'); else if (Date.now() - t0 > 10000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (the server re-rendered #count) within 10 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 11 | `web_element_set_value` | `{"selector": "#name", "text": "QA"}` | true |
| 12 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('echo')?.textContent === 'QA')) ok('ready'); else if (Date.now() - t0 > 10000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (#echo shows the bound value) within 10 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 13 | `web_blazor_get_state` | — | statuses has {text "Count: 1"}; controls has {id name, value "QA"} |
| 14 | `web_blazor_inspect` | — | detected=true; hostingModel=server |
| 15 | `web_blazor_inspect_circuit` | — | detected=true; blazorEndpointResourceCount >= 1 (the /_blazor connection) |
| 16 | `web_blazor_inspect_wasm` | — | detected=false: no WebAssembly resources on a server page |
| 17 | `web_disconnect` | — | success |
| 18 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |

**Expected result**: State changes match the component.

**Independent oracle**: #count and #echo read in the page.

### S18-006 — Blazor WASM and auto

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-BLAZOR |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint} and has a tab whose url contains ${fx.wasmUrl}; open one there if missing. Never use the user's own browser |
| 2 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "${fx.wasmUrl}"}` | backend=cdp; url contains ${fx.wasmUrl}; no requestedUrlMatched=false (the precondition tab was found) |
| 3 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 4 | `web_navigate` | `{"url": "${fx.wasmUrl}"}` | navigation to ${fx.wasmUrl} requested |
| 5 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.body?.dataset.qaInteractive === 'true')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.wasmUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 6 | `web_blazor_wait_ready` | `{"timeoutMilliseconds": 10000}` | ready=true; timedOut=false |
| 7 | `web_blazor_inspect` | — | detected=true; hostingModel=webassembly |
| 8 | `web_blazor_inspect_wasm` | — | detected=true; wasmResourceCount >= 1 |
| 9 | `web_blazor_trigger_event` | `{"selector": "#increment", "eventName": "click"}` | found=true; dispatched=true |
| 10 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('count')?.textContent === '1')) ok('ready'); else if (Date.now() - t0 > 10000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (#count is 1) within 10 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 11 | `web_disconnect` | — | success |
| 12 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |
| 13 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint} and has a tab whose url contains ${fx.autoUrl}; open one there if missing. Never use the user's own browser |
| 14 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "${fx.autoUrl}"}` | backend=cdp; url contains ${fx.autoUrl}; no requestedUrlMatched=false (the precondition tab was found) |
| 15 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 16 | `web_navigate` | `{"url": "${fx.autoUrl}"}` | navigation to ${fx.autoUrl} requested |
| 17 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.body?.dataset.qaInteractive === 'true')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.autoUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 18 | `web_blazor_wait_ready` | `{"timeoutMilliseconds": 10000}` | ready=true; timedOut=false |
| 19 | `web_blazor_inspect` | — | detected=true; hostingModel is server or webassembly, whichever runtime the page has loaded (the tool has no 'auto' value) |
| 20 | `web_blazor_trigger_event` | `{"selector": "#increment", "eventName": "click"}` | found=true; dispatched=true |
| 21 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('count')?.textContent === '1')) ok('ready'); else if (Date.now() - t0 > 10000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (#count is 1) within 10 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 22 | `web_disconnect` | — | success |
| 23 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |

**Expected result**: WASM and auto pages are detected with their loaded runtime and respond to events.

**Independent oracle**: #count read in the page.

### S18-007 — Blazor WASM is recognized without the list of loaded files

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-BLAZOR |
| Tools | `web_blazor_inspect`, `web_connect`, `web_disconnect`, `web_js_execute` |
| Execution | auto |
| C# test | [S18_Web/BlazorDetectionTests.cs](../E2E/NetVsMcp.E2E.Tests/S18_Web/BlazorDetectionTests.cs) |

**Procedure**

1. Open the Blazor WebAssembly page and empty the browser's list of loaded files.
2. Call `web_blazor_inspect`.

**Expected result**: Blazor is detected with the hosting model `webassembly`.
