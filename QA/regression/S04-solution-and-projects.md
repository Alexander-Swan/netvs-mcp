# S04 Solution and projects — regression cases

Open/close, overview, project files, references, startup project, configuration.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-027](#reg-027--reference-resolution-by-name-and-path) | Reference resolution by name and path | P0 | regression | FX-FULL |

### REG-027 — Reference resolution by name and path

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | project_add_reference rejected solution project names and relative paths. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S04-005 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_add_reference` | `{"projectName": "${fx.testsProject}", "reference": "${fx.consoleProject}", "referenceType": "project"}` | — |
| 2 | `project_remove_reference` | `{"projectName": "${fx.testsProject}", "reference": "${fx.consoleProject}", "referenceType": "project"}` | — |

**Expected result**: Resolved and removed; project file byte-identical.

**Independent oracle**: Byte diff.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.
