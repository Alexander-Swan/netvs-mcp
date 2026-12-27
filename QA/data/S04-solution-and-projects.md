# S04 Solution and projects — data cases

Open/close, overview, project files, references, startup project, configuration.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S04-DT01](#s04-dt01--project-file-formatting-is-preserved) | Project file formatting is preserved | P1 | positive | FX-FULL |

### S04-DT01 — Project file formatting is preserved

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_add_reference` | `{"projectName": "${fx.testsProject}", "reference": "${fx.consoleProject}", "referenceType": "project"}` | — |
| 2 | `project_remove_reference` | `{"projectName": "${fx.testsProject}", "reference": "${fx.consoleProject}", "referenceType": "project"}` | — |

**Expected result**: Comments, whitespace and item order of the .csproj are byte-identical afterwards.

**Independent oracle**: Byte diff.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.
