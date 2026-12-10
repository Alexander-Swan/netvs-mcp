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

Only the elected router writes shared settings, analytics, client configuration, and session manifests. Other VS instances use management RPC. Analytics writes retain the existing serialized service behavior; no additional process opens the database for normal product operation. Native SQLite is loaded from the extension directory without changing the VS process's DLL search path.

Settings survive takeover. Live registrations are rebuilt from reconnecting extensions, including their event buffers. The endpoint may briefly disconnect during takeover. Clients should reconnect and reconcile operation state; they must not replay a mutation simply because its response was lost. Router-local caches and operation identifiers can expire on takeover.

Debug analytics for the framework host lives under `%LOCALAPPDATA%/NetVsMcp/Debug/Analytics`, since the VS executable directory is not a writable application data location. Release retains its existing analytics location.

## Lifecycle and compatibility

Every loaded VS instance participates, including an instance with no solution. The extension host does not enable standalone-broker idle shutdown: a disconnecting follower must never shut down another instance's router or Visual Studio itself.

When the router exits, a waiting extension acquires the abandoned/released mutex, starts the same endpoint, and accepts fresh registrations. The registration connection's existing ownership checks prevent stale disconnect cleanup from deleting a replacement connection.

An extension-hosted router negotiates the retained-state callback before accepting a session. Older extensions without this callback must be updated rather than routed with weaker failover guarantees. The standalone compatibility host retains its existing registration behavior.

When the final VS instance closes, the endpoint goes away. Launch-instance tools and other tool removals are deferred; this migration preserves the exposed tool catalog.

The management panel retries every three seconds while loaded and stops its timer when unloaded. Startup or takeover failures clear automatically after reconnection. Background refreshes update session and client information without replacing unsaved settings; the form retains its original generation/revision so stale saves are still rejected.

On the first VS startup after installation, one instance opens the Clients page for registration. The router coordinates a short-lived onboarding claim across instances and persists completion only after the page opens. A failed open releases the claim for retry; an unfinished claim expires after 30 seconds. The existing onboarding flag is honored, so ordinary restarts and upgrades do not repeatedly show the welcome.

The standalone application and its tests remain as compatibility fixtures during migration. It is no longer part of the default VSIX payload or extension startup path. Release installation/update and full removal of obsolete standalone packaging require a separate release transition.

## Visual Studio runtime validation

The VSIX registers the exact embedded command-table resource name and an explicit binding redirect for the SSE servicing assembly. Test-runner binding redirects do not apply inside Visual Studio; package loading and MCP initialization must also be verified in an installed experimental profile. Framework HTTP startup/request failures are persisted to per-process host logs in the configured log directory.

A live Debug check in an isolated VS 2026 profile verified two registered extensions behind one listener, twelve concurrent reads routed to the selected solutions, and takeover after forcibly exiting the router process. The surviving extension retained its automation pause state, then resumed successfully. Shared analytics remained readable after takeover. The status-bar shortcut and Sessions, Settings, Clients, and Statistics tabs were inspected; client registration and settings writes were covered by automated tests without altering installed client configuration. The web-automation and read-profile endpoints initialized successfully. Closing the final test instance released port 5051 while the existing Release endpoint remained available.

This is targeted architecture validation, not a complete live sweep of every tool or Release installation behavior.
