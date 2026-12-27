# S07 Build, diagnostics and output — regression cases

Builds, cancel/status, error list, document diagnostics, output panes.

2 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-006](#reg-006--waited-build-returns-its-own-summary) | Waited build returns its own summary | P0 | regression | FX-CONSOLE |
| [REG-007](#reg-007--output-writes-are-readable-immediately) | Output writes are readable immediately | P0 | regression | FX-CONSOLE |

### REG-006 — Waited build returns its own summary

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | A waited build returned before its summary was in the Build pane, or accepted an earlier build's output. |
| Fixed in | 9f4de6b |
| Defect status | fixed |
| Related | S07-001, S07-002 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_solution` | `{"waitForBuildToFinish": true}` | — |
| 2 | `build_project` | `{"projectName": "${fx.consoleProject}", "waitForBuildToFinish": true}` | — |
| 3 | `output_read` | `{"paneName": "Build"}` | second summary present |

**Expected result**: The read after each waited build contains that build's summary.

**Independent oracle**: Timestamps in the summaries.

### REG-007 — Output writes are readable immediately

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | output_write returned before the text was readable; identical writes looked already present. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S07-006 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_write` | `{"paneName": "QA Reg", "text": "M"}` | — |
| 2 | `output_write` | `{"paneName": "QA Reg", "text": "M"}` | — |
| 3 | `output_read` | `{"paneName": "QA Reg"}` | MM |

**Expected result**: Each write, including repeats and whitespace, is visible on the next read.

**Independent oracle**: Exact pane text.
