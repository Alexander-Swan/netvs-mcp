# Browser CDP Automation

Use `web_connect` to connect to a Chromium CDP endpoint, such as a browser launched with `--remote-debugging-port=9222`.

```json
web_connect({ "target": "9222", "url": "https://localhost:5001/", "sessionId": "..." })
web_dom_query({ "selector": "#submit-button", "sessionId": "..." })
web_element_click({ "selector": "#submit-button", "sessionId": "..." })
web_disconnect({ "sessionId": "..." })
```

`url` on `web_connect` selects an already open tab whose URL or title contains it; it does not navigate. If no tab matches, the result says so with `requestedUrlMatched: "false"`; call `web_navigate` with the URL. A successful connect or navigation can return before the page has rendered: repeat `web_dom_query` until the element exists.

After connecting, check `value.metadata.backend`, not just success. `backend: "cdp"` means real browser automation. `browser-shell-uia` and `http-fetch` are lower-fidelity fallbacks. Use a browser/profile authorized for the task; CDP controls real tabs and page state. Inspect the connected URL and `requestedUrlMatched` before navigating or mutating a page.

`web_dom_get` returns markup, which does not contain text typed into inputs; read an input's current `value` with `web_js_execute`. `web_dom_get` and `web_dom_query` operate on the most recent connected/navigated URL; they do not accept a URL parameter.

A typical workflow is connect, inspect `web_status`/the actual URL, navigate if needed, query the rendered DOM, act with `web_element_click`/`web_element_set_value`, and re-query to verify the expected change. Use `web_js_execute` only for an authorized script and inspect its result; `web_console`/`web_network` provide observed browser events, not proof that a page action succeeded. `web_screenshot` returns a base64 PNG in `value.text`; screenshots describe appearance, not private application state. A disconnect releases the connection; it does not imply that browser tabs or processes were closed.

Specialized Blazor operations: `web_blazor_inspect`, `web_blazor_wait_ready`, `web_blazor_get_components`, `web_blazor_get_state`, `web_blazor_trigger_event`, `web_blazor_inspect_circuit`, and `web_blazor_inspect_wasm`.

`web_blazor_*` tools report observable browser-side Blazor state. They can detect readiness, component markers, DOM-visible state, Server circuit indicators, and WebAssembly runtime resources, but they do not expose private .NET component fields.

`web_blazor_wait_ready` with `ready: true` means that the Blazor runtime is loaded, not that a component is interactive yet; `hostingModel` can be `unknown`. An event sent too early is lost even though `web_blazor_trigger_event` reports `dispatched: true`. Wait for something the application shows only when interactive, and check the effect after the event.

`web_js_execute`, `web_blazor_*`, real console events, and network events require CDP. Disconnect when finished.
