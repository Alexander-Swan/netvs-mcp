# Visual Studio management UI

The management UI lives in Visual Studio. The separate broker window and Windows tray icon are no longer part of normal operation. This filename is retained for existing links.

## Status-bar menu

The NetVsMcp status item shows the number of connected sessions without parentheses: `R5` on the master (router) instance and `5` on other instances when five sessions are connected. Click it for:

- **Open NetVsMcp:** open the management window.
- **Settings:** open directly on the Settings tab.
- **Make this instance master:** transfer router ownership to this VS instance without opening the window.

The master action is disabled when disconnected or already master. The status item reports reconnecting while the endpoint is unavailable. **Tools > NetVsMcp** remains available independently of the status item.

## Management window

Controls follow the Visual Studio theme, with horizontal navigation:

- **Sessions:** a table with Solution, Session, and Path. The header offers Refresh and Make this instance master.
- **Settings:** connection, directory, logging, and optional usage analytics preferences. Default and active port/directory values are shown explicitly.
- **Clients:** detected MCP clients, registration actions, backup preference, and manual URL/configuration copy actions for both `/mcp` and `/mcp-wu`.
- **Statistics:** aggregate usage in Debug builds only.

Only detected clients appear. Already registered clients do not show a redundant Register button. Registration preserves unrelated settings and uses a configuration backup by default. The backup preference is saved immediately.

The panel refreshes every three seconds while loaded and automatically recovers from startup timeouts and router reconnects. Background updates preserve unsaved form edits; generation/revision checks reject stale saves.

## First installation

One participating instance opens the Clients page for initial registration. A router-coordinated claim prevents duplicate welcome windows. Completion is persisted only after the page opens; failed or expired claims can retry. Existing onboarding state is preserved on upgrade.

## Settings and persistence

Settings remain in `%LOCALAPPDATA%\NetVsMcp\settings.json`. Only the elected router writes shared settings, session manifests, client configuration, and analytics. Followers use management RPC.

Changes apply without restarting VS. Port and directory changes recreate the router runtime while retaining ownership, briefly reconnecting sessions. Validation checks port availability and directory writeability before saving; failed startup restores the previous connectivity settings. A port change requires updating client endpoint URLs.

Usage analytics are disabled by default. Release uses `%LOCALAPPDATA%\NetVsMcp\Analytics\analytics.db`; Debug uses `%LOCALAPPDATA%\NetVsMcp\Debug\Analytics\analytics.db`. Stored data consists of aggregate counters, sizes, token estimates, and durations, not full arguments, responses, source, or debugger values. Audit logs remain separate and are available through the existing log tools and endpoint.

There are no Start at Login, standalone update, or Exit actions in the extension UI. The router runs while at least one participating VS instance remains open. See [setup](SETUP.md) and [ownership, migration, and live settings](extension-hosted-router.md).