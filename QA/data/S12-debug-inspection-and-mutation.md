# S12 Debug inspection and mutation — data cases

Stack, locals, evaluation, expansion, watches, threads, modules, Hot Reload.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S12-DT01](#s12-dt01--expansion-of-a-10000-element-collection-is-complete) | Expansion of a 10,000-element collection is complete | P1 | positive | FX-CONSOLE |

### S12-DT01 — Expansion of a 10,000-element collection is complete

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Preconditions**

- Paused in Main at debugLine of QaConsole (i = 0), set up by the case's first steps.

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound — capture: name |
| 3 | `debug_start` | — | running |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at debugLine in Main (i = 0) — capture: stopId, generation, processId |
| 5 | `debug_expand` | `{"expression": "bigList", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "childOffset": 0, "maxChildren": 100, "maxNodes": 200, "allowFunctionEvaluation": true}` | root bigList, Count = 10000; children [0]..[99] with values 0..99; nextOffset 100; save it as ${offset} — capture: offset, offset=..nextOffset |
| 6 | `debug_expand` | `{"expression": "bigList", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "childOffset": "${offset}", "maxChildren": 100, "maxNodes": 200, "allowFunctionEvaluation": true}` | the next 100 children, [${offset}].. with value equal to the index; save the new nextOffset as ${offset} — capture: offset, offset=..nextOffset |
| 7 | fixture action | — | repeat the previous step with the returned nextOffset until a page has no nextOffset for elements (100 pages in all, 98 more calls). Every call uses the same stopId/generation and must not be rejected as stale |
| 8 | fixture action | — | across all pages: exactly 10,000 element children [0]..[9999], each value equal to its index; no gap, no duplicate, no reordering; page boundaries at multiples of 100; non-element members (Raw View, Count) not counted |
| 9 | `debug_status` | — | still paused with the same stopId: paging did not resume the program |
| 10 | `debug_stop` | — | design mode |

**Expected result**: All 10,000 children appear once, in order, through pages of at most 100.

**Independent oracle**: bigList = Enumerable.Range(0, 10_000): element i has value i.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.
