# S13 Breakpoints and dependencies — regression cases

Breakpoint set/list/enable/remove, groups, hit counts, conditions, dependencies.

3 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-014](#reg-014--ambiguous-breakpoint-names-are-rejected) | Ambiguous breakpoint names are rejected | P0 | regression | FX-PATHS |
| [REG-015](#reg-015--breakpoint_set-request-errors) | breakpoint_set request errors | P0 | regression | FX-CONSOLE |
| [REG-016](#reg-016--no-hit-count-type-without-a-condition) | No hit-count type without a condition | P0 | regression | FX-CONSOLE |

### REG-014 — Ambiguous breakpoint names are rejected

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-PATHS |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | breakpoint_remove/enable by name acted on every breakpoint sharing a VS-generated name. |
| Fixed in | f68a615 |
| Defect status | fixed |
| Related | S13-004 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.sharedA}", "line": "${fx.sharedLine}", "groupName": "${case.group}"}` | bound; save its VS-generated name as ${sharedName} — capture: sharedName, sharedName=$ |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.sharedB}", "line": "${fx.sharedLine}", "groupName": "${case.group}"}` | same generated name |
| 3 | `breakpoint_remove` | `{"name": "${sharedName}"}` | rejected |
| 4 | `breakpoint_list` | — | both still listed |
| 5 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | both removed |

**Expected result**: Nothing changes on an ambiguous name.

**Independent oracle**: breakpoint_list.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location.

### REG-015 — breakpoint_set request errors

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | breakpoint_set reported rejected locations and unusable trace paths as internal failures. |
| Fixed in | f68a615 |
| Defect status | fixed |
| Related | S13-005 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": 999999, "groupName": "${case.group}"}` | request error |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "message": "x", "filePath": "Z:/no/such/dir/t.jsonl", "groupName": "${case.group}"}` | request error |

**Expected result**: Errors are request errors with guidance; no orphan breakpoint.

**Independent oracle**: breakpoint_list.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}.

### REG-016 — No hit-count type without a condition

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | Breakpoints without a hit-count condition reported hitCountType '1'. |
| Fixed in | f68a615 |
| Defect status | fixed |
| Related | S13-002 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | — |
| 2 | `breakpoint_list` | — | no hitCount/hitCountType fields |

**Expected result**: Only breakpoints with a condition report it, by name.

**Independent oracle**: breakpoint_list.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location.
