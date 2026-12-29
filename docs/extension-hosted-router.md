# Extension-hosted router

The Visual Studio extension hosts the NetVsMcp endpoint. The first participating instance owns the router; other instances register through the existing named-pipe RPC connection. Clients continue to use `/mcp`, `/mcp-wu`, discovery profiles, `/health`, and `/logs`.

Debug uses port 5051 and the `netvs-mcp-debug-` pipe prefix; Release uses port 5050 and `netvs-mcp-`. Existing persisted port overrides continue to apply. The ownership mutex includes the current user and build channel.

## Implementation order

1. Verify the pinned MCP SDK on .NET Framework 4.7.2. The protocol and Streamable HTTP transport support .NET Standard 2.0; the ASP.NET Core adapter requires modern .NET.
2. Multi-target the runtime, services, and analytics libraries. Retain the modern target for the existing regression suite and standalone-host compatibility during migration.
3. Add a managed loopback HTTP adapter for the framework target, using the SDK's protocol transport. Run the existing HTTP regression cases against both adapters.
4. Start router election from the VS package. One dedicated thread acquires and holds the named mutex, starts the listeners, and releases ownership after shutdown. Followers wait for ownership while independently reconnecting and registering over the pipe.
5. Retain mutation ownership and automation pause state in each target extension. Router loss does not replay commands or release a target's active mutation guard.
6. Route settings, client registration, and statistics through the owner. Use atomic settings replacement and generation/revision checks to reject stale UI updates after takeover.
7. Expose a status-bar entry and Tools > NetVsMcp, opening the sessions, settings, clients, and statistics tool window. Keep shell-template access isolated because Visual Studio has no public clickable status-item API.
8. Stop bundling or launching the broker executable. Verify native SQLite and guide assets in the VSIX, Debug/Release builds, concurrent startup, takeover, and live VS package loading.

## Ownership and persistence

Only the elected router writes shared settings, analytics, client configuration, and session manifests. Other VS instances use management RPC. Analytics writes retain the existing serialized service behavior; no additional process opens the database for normal product operation. The statistics are approximate: a router that stops does not save the calls of its last moment, so that the next router never waits for the database. Native SQLite is loaded from the extension directory without changing the VS process's DLL search path.

Settings survive takeover. Live registrations are rebuilt from reconnecting extensions, including their event buffers. The endpoint may briefly disconnect during takeover. Clients should reconnect and reconcile operation state; they must not replay a mutation simply because its response was lost. Router-local caches and operation identifiers can expire on takeover.

Debug analytics for the framework host lives under `%LOCALAPPDATA%/NetVsMcp/Debug/Analytics`, since the VS executable directory is not a writable application data location. Release retains its existing analytics location.

## Lifecycle and compatibility

Every loaded VS instance participates, including an instance with no solution. The extension host does not enable standalone-broker idle shutdown: a disconnecting follower must never shut down another instance's router or Visual Studio itself.

When the router exits, a waiting extension acquires the abandoned/released mutex, starts the same endpoint, and accepts fresh registrations. The registration connection's existing ownership checks prevent stale disconnect cleanup from deleting a replacement connection.

The status-bar shortcut shows a NetVsMcp icon and the connected session count, without parentheses: `R5` on the router (master) and `5` on other instances when five sessions are connected. The window header can make its own VS instance the master. An explicit handoff records a short-lived preference for that registered process before the current owner drains and releases its mutex. Other contenders defer to the preferred process; a missing process or an expired preference allows normal election again. With no explicit preference, mutex acquisition decides the next owner; there is no fixed ordering among waiting instances.

Extension settings apply without restarting Visual Studio. Analytics and other runtime preferences update immediately. Changing the HTTP port, log directory, or session directory recreates the router runtime while retaining its ownership mutex; participating extensions reconnect automatically. A changed port requires updating the agent's endpoint URL. Port and directory checks reject invalid changes before saving. If runtime startup fails after saving, the previous port and directories are restored and the panel reports the failure. The standalone compatibility host retains its existing configuration lifecycle.

An extension-hosted router negotiates the retained-state callback before accepting a session. Older extensions without this callback must be updated rather than routed with weaker failover guarantees. The standalone compatibility host retains its existing registration behavior.

When the final VS instance closes, the endpoint goes away. Launch-instance tools and other tool removals are deferred; this migration preserves the exposed tool catalog.

The management panel retries every three seconds while loaded and stops its timer when unloaded. Startup or takeover failures clear automatically after reconnection. Background refreshes update session and client information without replacing unsaved settings; the form retains its original generation/revision so stale saves are still rejected.

On the first VS startup after installation, one instance opens the Clients page for registration. The router coordinates a short-lived onboarding claim across instances and persists completion only after the page opens. A failed open releases the claim for retry; an unfinished claim expires after 30 seconds. The existing onboarding flag is honored, so ordinary restarts and upgrades do not repeatedly show the welcome.

Before starting router election, the extension removes the legacy broker's per-user Windows Run entry and stops verified same-user broker processes from its own build channel. It reads the broker's assembly configuration without loading its assemblies into VS, preserving Debug/Release isolation. Shutdown first requests a normal window close, then terminates an unresponsive or hidden legacy process after a bounded wait. Verified stopped executables are moved to reversible `.retired-*` backups so old loaded extensions cannot relaunch them. Concurrent upgrades serialize cleanup; cleanup failures are logged and retried on a subsequent VS startup. Missing historical Release startup targets are also removed. Unrelated startup commands and unidentified existing executables are preserved.

The status-bar shortcut opens a themed menu with direct Settings navigation and Make this instance master. The latter is disabled while disconnected or when this instance already owns the router.

Historical source remains outside the current build and deployment path, but the standalone application entry point exits without starting a listener or tray icon. Standalone publishing and MSI builds are explicitly rejected. Neither project is a direct solution build target; the VSIX has no broker publish or payload targets and no process launcher or installation infobar. Shared libraries keep their existing names and continue to supply the extension-hosted runtime.

CI, release, and Marketplace workflows validate the extension-hosted runtime assets and reject retired standalone broker payloads. Release publishing uploads the VSIX and its SHA-256 checksum only; the shipped extension DLL and packaged manifest are checked against the intended version. Router-hosting regression tests run alongside the existing runtime and VSIX suites.

## Visual Studio runtime validation

The VSIX registers the exact embedded command-table resource name and an explicit binding redirect for the SSE servicing assembly. Test-runner binding redirects do not apply inside Visual Studio; package loading and MCP initialization must also be verified in an installed experimental profile. Framework HTTP startup/request failures are persisted to per-process host logs in the configured log directory.

A live Debug check in an isolated VS 2026 profile verified two registered extensions behind one listener, twelve concurrent reads routed to the selected solutions, and takeover after forcibly exiting the router process. The surviving extension retained its automation pause state, then resumed successfully. Shared analytics remained readable after takeover. The status-bar shortcut and Sessions, Settings, Clients, and Statistics tabs were inspected; client registration and settings writes were covered by automated tests without altering installed client configuration. The web-automation and read-profile endpoints initialized successfully. Closing the final test instance released port 5051 while the existing Release endpoint remained available.

This is targeted architecture validation, not a complete live sweep of every tool or Release installation behavior.
