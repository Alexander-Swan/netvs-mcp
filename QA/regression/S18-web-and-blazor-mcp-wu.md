# S18 Web and Blazor (/mcp-wu) — regression cases

Dedicated CDP browser, DOM/JS/console/network, Blazor server/WASM/auto.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-022](#reg-022--web_connect-with-no-matching-tab) | web_connect with no matching tab | P0 | regression | FX-WEB |

### REG-022 — web_connect with no matching tab

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp-wu |
| Fixture | FX-WEB |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | web_connect gave no hint when no open tab matched the url. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S18-004 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint}; note the urls of its page tabs (GET ${run.cdpEndpoint}/json/list). None contains http://127.0.0.1:1/none |
| 2 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "http://127.0.0.1:1/none"}` | success, backend=cdp, requestedUrlMatched=false; text says no open browser tab matches 'http://127.0.0.1:1/none', names the tab it connected to and suggests web_navigate; url is one of the noted page tabs, never the requested one — capture: fallbackUrl |
| 3 | `web_status` | — | connected=true; backend=cdp; target=${run.cdpEndpoint}; url is that fallback tab's url, not http://127.0.0.1:1/none |
| 4 | fixture action | — | the fallback tab was not navigated: its url in /json/list is unchanged |
| 5 | `web_disconnect` | — | success |
| 6 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |

**Expected result**: requestedUrlMatched=false with the tab actually used and a web_navigate hint.

**Independent oracle**: Response text and metadata; /json/list.
