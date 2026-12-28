# Setup

NetVsMcp runs inside the Visual Studio extension. One VS instance hosts the loopback HTTP MCP endpoint and routes requests over named pipes to the other instances. There is no separate broker application to install or start.

## Install and upgrade

1. Install NetVsMcp from the [Visual Studio Marketplace](https://marketplace.visualstudio.com/items?itemName=AlexSwan.NetVS-mcp), or use the [VSIX release assets](https://github.com/Alexander-Swan/netvs-mcp/releases). Reload Visual Studio when the extension installer requires it.
2. Open Visual Studio. One loaded extension becomes the router.
3. On first installation, the NetVsMcp window opens on **Clients** so you can register your MCP client. You can reopen it through **Tools > NetVsMcp**.
4. Register a detected client or copy manual configuration, then restart or reload your MCP client.
5. Open solutions and route requests by session ID or full solution path when several instances are available.

The extension targets amd64 Visual Studio 2022 and 2026 and runs on .NET Framework 4.7.2. Normal extension use does not require the standalone broker's .NET 10 Desktop Runtime. Optional Test Explorer integration requires supported VS 18 APIs; CLI tests remain the default backend.

On upgrade from the old architecture, the extension removes the legacy broker's per-user Windows startup entry and stops verified same-user broker processes from the matching build channel before starting router election. Debug and Release remain isolated. Persisted settings and client endpoint URLs are retained. Do not install or launch the legacy broker MSI as a fallback for this version.

## Management and settings

The NetVsMcp status-bar item shows the connected session count: `R5` on the master (router) instance and `5` on other instances when five sessions are connected. Click it to open its menu. **Settings** opens the Settings tab directly; **Make this instance master** transfers router ownership without opening the window. It is disabled when this instance is already master or disconnected.

**Tools > NetVsMcp** provides:

- **Sessions:** connected Visual Studio instances.
- **Settings:** HTTP port, log and session-manifest directories, logging level, and optional usage analytics.
- **Clients:** detected MCP clients, registration backups, and manual configuration for both endpoints.
- **Statistics:** usage information in Debug builds only.

Settings apply without restarting VS. Port and directory changes briefly reconnect the router; invalid changes are rejected, and failed startup restores the previous port and directories. If you change the port, update your MCP clients' endpoint URLs. Blank port and directory fields restore the defaults shown in the panel.

## Build from source

Prerequisites are Windows, Visual Studio extension development tooling, and a .NET SDK compatible with the solution's target frameworks.

```powershell
dotnet restore .\NetVsMcp.slnx
.\scripts\build.ps1 -Configuration Debug
```

Install the resulting VSIX into an experimental VS profile or launch the VSIX project under the debugger. Open that VS instance to start the endpoint; running the legacy broker project is unnecessary.

Debug uses port **5051**, the `netvs-mcp-debug-*` pipe, and MCP client names `netvs-debug` / `netvs-debug-web-automation`. Release uses port **5050**, the `netvs-mcp-*` pipe, and `netvs` / `netvs-web-automation`. Persisted port overrides take precedence. Debug analytics live under `%LOCALAPPDATA%\NetVsMcp\Debug\Analytics`.

Historical broker and installer source is retained outside the current build and deployment path. The old application entry point exits without hosting, and standalone publish/MSI targets reject builds. Use the VSIX for deployment; its shared runtime libraries still retain their existing `NetVsMcp.Broker.*` names.

## Endpoints and MCP client configuration

Release defaults:

| Purpose | URL |
| --- | --- |
| Status | `http://127.0.0.1:5050/` |
| Health | `http://127.0.0.1:5050/health` |
| Main MCP tools | `http://127.0.0.1:5050/mcp` |
| Optional debuggee UI/browser tools | `http://127.0.0.1:5050/mcp-wu` |

Port **5051 is for contributors only**, used by Debug builds with the same endpoint paths. Normal users use the Release default, **5050**. Existing discovery profiles and endpoint paths remain supported.

On **Clients**, use **Register** for a detected client. Existing registrations are recognized by endpoint URL; unrelated configuration is preserved. Configuration backups are enabled by default and can be changed on this tab. Already registered clients do not show a redundant Register action. Manual registration below the client list provides URL and configuration copy actions for both endpoints.

For manual configuration:

```json
{
  "mcpServers": {
    "netvs": {
      "type": "http",
      "url": "http://127.0.0.1:5050/mcp"
    },
    "netvs-web-automation": {
      "type": "http",
      "url": "http://127.0.0.1:5050/mcp-wu"
    }
  }
}
```

The second entry is optional. Use loopback hosts such as `127.0.0.1` or `localhost`; do not expose the listener through a proxy or port forwarding. Clients may use JSON, TOML, or a configuration UI; use their HTTP transport with the same endpoint URL.

## Best-practices guides

The endpoint exposes small guide entrypoints through `guide://netvsmcp/...` resources and `netvs_get_best_practices`. Read the matching entrypoint and only the focused references needed for the operation. These guides supply Visual Studio workflow judgment; users can refine them through their own agent instructions. See the [guide overview](../README.md#best-practices-guides).

## Sessions and failover

Every loaded extension participates, including instances without a solution. A per-user, per-channel mutex permits one router and shared persistence writer. Other instances register their IDE state through named pipes.

When the master closes or is killed, a waiting instance takes ownership and rebuilds registrations. Without an explicit handoff, mutex acquisition decides which contender wins; there is no fixed priority among five or any other number of open instances. An explicit Make master action temporarily prefers the selected process.

Clients reconnect after a brief endpoint interruption. Reconcile command state before retrying: mutations are never automatically replayed. Closing the final participating VS instance stops the endpoint. See [architecture and migration](extension-hosted-router.md).

## Troubleshooting

- **Endpoint unavailable:** keep at least one VS instance open with the extension loaded, check its status item, and query `/health` on the configured port.
- **Port conflict:** check Settings and stop unrelated listeners or choose another port. Do not start the legacy broker to recover the endpoint.
- **Panel waiting for startup:** it retries automatically every three seconds while loaded; no Refresh click is required.
- **Missing session:** verify the extension is loaded in the intended VS profile. Use an explicit session ID or full solution path when routing.
- **Upgrade conflict:** update all participating extensions. Cleanup targets matching-channel, same-user legacy brokers; failures are logged for diagnosis and retried on a subsequent VS startup.
