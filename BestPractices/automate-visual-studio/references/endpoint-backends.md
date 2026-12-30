# Endpoint Split And Backends

The broker serves tools over two MCP endpoints:

- `console_*` tools are on the default `/mcp` endpoint.
- `ui_*` and `web_*` tools are only on the opt-in `/mcp-wu` endpoint.

If a client is connected only to `/mcp`, `ui_*` and `web_*` calls fail as missing tools. Confirm the second MCP server connection before troubleshooting individual automation calls.

`netvs_get_best_practices` is a default-endpoint tool. A client connected only to `/mcp-wu` can read the advertised `guide://netvsmcp/...` MCP resources, or connect to `/mcp` for the guide tool. For example, the UI reference resource is `guide://netvsmcp/automate-visual-studio/references/ui-automation.md`. Do not interpret a guide tool absent from `/mcp-wu` as an unavailable automation backend.

`ui_*` and `web_*` results retain an outer `success`/`value` envelope for routing/RPC. The inner `value` has `supported`, `success`, `message`, `text`, and `metadata`. Check MCP `isError` and both levels: outer success does not prove that the requested automation action succeeded. `text` can itself contain serialized JSON or base64 rather than plain prose.

`console_*` results have no envelope: `console_get_info` and `console_read` return `supported`, `text` and `metadata` directly, `console_send` returns `true`, and failures set `isError`.

Check `value.metadata.backend` (`metadata.backend` for `console_*`). Backends include `uia`, `uia-input`, `uia-value-pattern`, `uia-invoke-pattern`, `cdp`, and `windows-console`. Lower-fidelity fallbacks include `sendkeys`, `sendkeys-fallback`, `browser-shell-uia`, `http-fetch`, and `visual-studio-output`. Inspect the actual backend before interpreting evidence; a fetched HTML document does not prove the rendered browser DOM or JavaScript state.
