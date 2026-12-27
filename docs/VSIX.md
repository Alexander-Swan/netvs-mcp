# Visual Studio Extension Integration

## Role and packaging

`NetVsMcp.Vsix` runs inside each Visual Studio instance and executes IDE operations using the Visual Studio SDK, Roslyn, and debugger APIs. One elected extension also hosts the loopback HTTP MCP endpoints and shared persistence. Other instances connect through a per-user, per-channel named pipe.

The extension targets `net472` and packages for amd64 Visual Studio installations in the manifest range `[17.0,19.0)` (Visual Studio 2022 and 2026). Individual features can require newer IDE APIs; optional Test Explorer integration requires the supported VS 18 API shape. A matching installation range does not guarantee every engine or backend supports every feature.

Building the VSIX requires Visual Studio extension development tooling. The VSIX packages the managed router runtime and its dependencies, not a separate broker executable. Legacy broker and MSI source remains historical reference outside the current build and deployment path. During upgrade, matching-channel, same-user legacy broker processes and their startup entry are cleaned up before election.

See [the manifest](../src/NetVsMcp.Vsix/source.extension.vsixmanifest), [the project](../src/NetVsMcp.Vsix/NetVsMcp.Vsix.csproj), and [setup](SETUP.md).

## Registration and reconnect

On initialization, the extension captures its process and solution state, participates in router election, registers with the elected router, and starts heartbeat and state publication. A dedicated thread holds the ownership mutex until listener and persistence cleanup completes. Followers reconnect and compete for ownership if the master exits. The header and status menu support explicit handoff. Disposal unregisters the session when possible.

The pipe is scoped to the Windows user. Registration includes the Visual Studio process, solution, active document, and debugger state. The router can route to several registered instances; callers should select an exact session or solution path when more than one instance is plausible.

Solution, active-window, debugger, build, and document-save observations are published through the existing connection. Publication is bounded and does not rely on MCP client notification support. Reconnects and event gaps require fresh authoritative state; commands are not replayed automatically. See the [event and operation contract](event-operation-contract.md).

## RPC surface

The connection carries registration calls from participating extensions to the router and IDE capability calls from the router to the target extension. Public MCP tool names use snake_case; internal StreamJsonRpc methods use names such as `DocumentReadAsync`, `BuildSolutionAsync`, and `DebugStatusAsync`.

The current wire contracts and methods are defined in:

- [Registration interface](../src/NetVsMcp.Contracts/Interfaces/IBrokerRegistrationRpc.cs)
- [Visual Studio session interface](../src/NetVsMcp.Contracts/Interfaces/IVisualStudioSessionRpc.cs)
- [Shared request and result types](../src/NetVsMcp.Contracts)
- [Extension RPC target](../src/NetVsMcp.Vsix/Capabilities/VisualStudioCapabilityRpcTarget.cs)

Contracts target both `net10.0` and `netstandard2.0`. The extension also uses local capability models where needed. Refer to these definitions for exact method signatures and additive result fields, and use `get_help` for the public MCP tool surface.

## Capability behavior

- **Documents and navigation:** operations use live IDE buffers and workspace state. Relative paths resolve against the routed solution. Compiler diagnostics and guarded source transformations bind to document or workspace versions; concurrent edits can invalidate a request.
- **Builds:** results identify the requested build and configuration. A nonwaiting response does not establish completion. Canceling a caller's wait does not cancel the build.
- **Debugger:** execution generations and pause IDs reject stale requests. Thread/frame inspection preserves selection where supported. Snapshot sections are optional and bounded. MCP responses use reduced JSON and deduplicate identical child state by default; debugger tools have no `compact` parameter.
- **Watches:** the extension retains its own expression list and evaluates it in debugger context. These tools do not edit Visual Studio's Watch window.
- **Immediate evaluation:** `immediate_execute` evaluates the supplied expression through the debugger API; it does not send keystrokes to the Immediate window. Evaluation can execute debuggee code and requires a paused session.
- **Exception settings:** the extension reads and updates settings through `EnvDTE90.Debugger3` when available. Unsupported debugger APIs return explicit evidence.
- **Tests:** CLI is the default backend. Explicit Test Explorer requests use the optional IDE adapter and never silently fall back to CLI. Native test IDs are selection evidence for the current discovery context; CLI results retain their own run identity.
- **Coverage:** structured line coverage is attached to a specific CLI test run and requires a compatible Coverlet setup. Results are paged and disclose missing or truncated evidence.
- **Modal dialogs:** the router inspects dialogs through Windows UI Automation so it can recover while the extension's UI thread is blocked. A modal response does not establish command completion.

Engine/backend prerequisites and older-extension compatibility are reported explicitly. Missing correctness-critical guards must not fall back to unguarded execution. Consult the focused [product guides](../README.md#best-practices-guides) before choosing a workflow.

## Localization

The extension UI (NetVsMcp window, status-bar item and menu, port-conflict info bar, Extension Manager name and description) follows the Visual Studio display language set in **Tools > Options > Environment > International Settings**. Satellite assemblies are selected from Visual Studio's `CurrentUICulture`, falling back to English. All 13 non-English Visual Studio languages are shipped: cs, de, es, fr, it, ja, ko, pl, pt-BR, ru, tr, zh-Hans, zh-Hant.

MCP tool descriptions, tool results, logs, exception messages and the best-practices guides stay English: agents and diagnostics consume them.

- UI text lives in `src/NetVsMcp.Vsix/Resources/Strings.resx` (English) and `Strings.<culture>.resx`. After editing `Strings.resx`, regenerate the checked-in `Strings.Designer.cs` (Run Custom Tool in Visual Studio). WPF's temporary markup-compile project cannot see build-generated sources, so the designer must stay checked in.
- Add every new key to all culture files with the same `{n}` placeholders. `StringResourceTests` fails on missing keys, placeholder drift or a stale designer.
- Localized Extension Manager text lives in `src/NetVsMcp.Vsix/Localization/<culture>/Extension.vsixlangpack`.
- The translations are AI-drafted. For non-English languages the NetVsMcp window shows a footer saying so, with a link to report translation issues. The footer is hidden when `TranslationNotice` is empty, which it is in English.
