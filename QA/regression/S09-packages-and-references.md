# S09 Packages and references — regression cases

NuGet search/list/install/update/uninstall, restore.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-009](#reg-009--project-edits-are-not-reverted) | Project edits are not reverted | P0 | regression | FX-CONSOLE |

### REG-009 — Project edits are not reverted

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | NuGet/reference tools saved a stale IDE model over their own edits, silently reverting them. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S09-002, S04-009 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `nuget_install` | `{"projectName": "${fx.consoleProject}", "packageId": "Humanizer.Core", "version": "2.14.1"}` | — |
| 2 | `nuget_update` | `{"projectName": "${fx.consoleProject}", "packageId": "Humanizer.Core", "version": "3.0.1"}` | — |
| 3 | `nuget_uninstall` | `{"projectName": "${fx.consoleProject}", "packageId": "Humanizer.Core"}` | — |

**Expected result**: The .csproj reflects each step; warnings-as-errors build has no VSTHRD010.

**Independent oracle**: Disk XML after each step.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.
