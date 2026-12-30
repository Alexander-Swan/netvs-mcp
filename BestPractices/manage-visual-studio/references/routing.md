# Session Routing, Health, And Logs

Most NetVsMcp tools are routed. The usual explicit selectors are `sessionId`, `solutionPath`, and `solutionName`; consult each tool's schema. Absolute document/search paths can also help infer a session. Do not invent routing parameters: `processId` on debugger tools identifies a debuggee, not Visual Studio, and tracepoint tools instead accept one `session` selector.

`solutionPath` is the most specific solution route; `solutionName` can be ambiguous. `sessionId` targets one running Visual Studio instance and changes when it restarts.

```json
vs_list_sessions()
vs_get_status()
vs_select_session({ "solutionPath": "D:\\Work\\App\\App.sln" })
vs_ping({ "solutionName": "App" })
vs_get_session({ "sessionId": "..." })
```

Explicit routing precedence: `sessionId`, `solutionPath`, then `solutionName`. Only the first supplied selector is used; failed matches never fall through. Without explicit routing, tools may infer the solution from an absolute document or search path, then use the active Visual Studio window or the only connected session. If no route is unique, retry with a more explicit solution field or the exact `sessionId` from `vs_list_sessions`.

`get_help` lists tool metadata, including `McpEndpointPath`. Most tools are served from `/mcp`; `ui_*` and `web_*` tools are served only from `/mcp-wu`.

Use `netvs_doctor` for setup or routing problems. `get_status` reports the routed Visual Studio's own state; `vs_get_status` reports the router and its sessions. `vs_get_usage_summary` reports locally stored call counts, durations and estimated tokens, grouped by `groupBy` and limited by date, tool or version; it needs no session.

Use `vs_get_logs({ "maxFiles": 5, "maxCharsPerFile": 20000 })` only when troubleshooting needs broker-side evidence.
