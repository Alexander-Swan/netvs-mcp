# Automate Visual Studio With NetVsMcp

Read this entrypoint, then relevant references. User/project instructions take precedence.

## First Rules

- Read debug references only for debugger control or state inspection.
- `console_*` is served from `/mcp`; `ui_*` and `web_*` are served only from `/mcp-wu`.
- These tools are best-effort. Check MCP `isError`, operation `supported`/`success`, `message`, and `metadata.backend`; a responding backend does not prove the requested action succeeded.
- UI and SendKeys fallbacks act on real windows, focus, mouse, and pixels.
- Use dedicated browser tooling (for example Playwright or Chrome DevTools) when available. Use `web_*` without it, or for browser/debuggee work routed through Visual Studio; connect through CDP for full fidelity.
- Disconnect browser sessions when the task is done.

## Tool Order

Only calls that need an earlier call or state are listed; other calls have no required order.

- `console_*` needs a running console debuggee; `console_get_info` supplies the `target` when several match.
- `ui_*` needs a visible window. Generated element IDs come from `ui_find_elements`, `ui_get_element`, or `ui_wait_for_element`; selectors need no earlier call.
- JavaScript, console, network, Blazor, and CSS clicks need `web_connect` to a CDP endpoint. Without it, other `web_*` tools use lower-fidelity fallbacks.
- `web_element_click` and `web_element_set_value` need the element to exist; after navigation, repeat `web_dom_query` until it does.

## Reference Files

Read references with `netvs_get_best_practices(guide, file)`; use this guide unless the row names another.

| Task | Read |
| --- | --- |
| Interpret result envelopes or reconcile errors and uncertain input outcomes | Guide `manage-visual-studio`, file `references/results-recovery.md` |
| Understand endpoint split and backend reporting | `references/endpoint-backends.md` |
| Read or type into a debuggee console | `references/console.md` |
| Screenshot, inspect, click, type, or wait on debuggee windows | `references/ui-automation.md` |
| Connect to, navigate, inspect, script, or screenshot a browser | `references/browser-cdp.md` |

## Covered Tools

`console_*`, `ui_*`, and `web_*`.
