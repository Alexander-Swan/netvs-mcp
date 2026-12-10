# Legacy NetVsMcp Broker Installer

This project is retained for older-release compatibility and tests. **Do not install this MSI for the current architecture.** Install the Visual Studio extension instead; it hosts the MCP endpoint directly and needs no separate broker or tray application. See [current setup](../../docs/SETUP.md).

On upgrade, the extension removes the legacy broker's per-user startup entry and stops verified same-user processes in the matching build channel. The packaging details below describe the retained legacy project, not the current installation path.

This project builds a per-user MSI for the NetVsMcp Broker tray app using WiX Toolset SDK.

Build the MSI:

```powershell
dotnet build .\src\NetVsMcp.Installer\NetVsMcp.Installer.wixproj -c Release
```

The installer project publishes `NetVsMcp.Broker` before packaging. By default the broker publish output is written to:

```text
artifacts\publish\NetVsMcp.Broker
```

The product version defaults to `VersionPrefix` in `Directory.Build.props`. Override the broker publish directory when needed:

```powershell
dotnet build .\src\NetVsMcp.Installer\NetVsMcp.Installer.wixproj -c Release /p:ProductVersion=0.2.0
dotnet build .\src\NetVsMcp.Installer\NetVsMcp.Installer.wixproj -c Release /p:BrokerPublishDir=C:\Temp\NetVsMcp.Broker\
```

The MSI installs the tray app under `%LocalAppData%\NetVsMcp\Broker` (a true per-user install, so no UAC elevation is required), adds a Start Menu shortcut, and installs the MIT license as `LICENSE.txt`.

Setup shows the MIT license for acceptance, then a Setup Options screen with checkboxes (all checked by default):

- **Create a desktop shortcut** for NetVsMcp Broker
- **Start NetVsMcp Broker automatically when I log in** (writes the same `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` entry the app itself uses)
- **Launch NetVsMcp Broker after setup finishes**
