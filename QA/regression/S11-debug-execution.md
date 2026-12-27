# S11 Debug execution — regression cases

Start/stop/restart/break/continue/step/run-to, stop identity, no-debug launch.

3 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-019](#reg-019--start-immediately-after-stop) | Start immediately after stop | P0 | regression | FX-CONSOLE |
| [REG-020](#reg-020--restarted-session-accepts-hot-reload) | Restarted session accepts Hot Reload | P0 | regression | FX-CONSOLE |
| [REG-028](#reg-028--debug_stop-in-design-mode) | debug_stop in design mode | P0 | regression | FX-CONSOLE |

### REG-019 — Start immediately after stop

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | Starting a debug session right after stopping one left the new session rejecting continue/stop. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S11-005 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound |
| 3 | `debug_start` | — | running |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | stopped |
| 5 | `debug_stop` | — | design mode |
| 6 | `debug_start` | — | running (started right after the stop) |
| 7 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | stopped at debugLine in the new process |
| 8 | `debug_continue` | — | accepted; running until the next hit |
| 9 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | stopped again (next iteration) |
| 10 | `debug_stop` | — | accepted; design mode |
| 11 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | the case's point removed |

**Expected result**: The new session is fully controllable.

**Independent oracle**: debug_get_mode.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-020 — Restarted session accepts Hot Reload

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | debug_restart left a session without a Hot Reload baseline that rejected edits. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S11-005, S12-010 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound |
| 3 | `debug_start` | — | running |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | stopped at debugLine (i = 0) — capture: generation |
| 5 | `debug_restart` | — | restarted; generation increases |
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the new process stopped at debugLine (i = 0) — capture: stopId, generation |
| 7 | `editor_replace` | `{"path": "${fx.program}", "startLine": "${fx.editLine}", "startColumn": 1, "endLine": "${fx.editLine}", "endColumn": 1, "text": "            hot = 2;\n"}` | inserted after `hot = 1;` |
| 8 | `debug_hot_reload_apply` | — | applied; not 'initialization was not confirmed' (the restarted session has a baseline) |
| 9 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | the case's point removed; other points untouched |
| 10 | `debug_continue` | — | running |
| 11 | fixture action | — | wait for the `end` record in ${fx.consoleOracle}; the restarted process's `visit` records after the first have hot = 2 |

**Expected result**: Hot Reload works after restart and changes the running program.

**Independent oracle**: QaConsole oracle of the restarted PID.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed. Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-028 — debug_stop in design mode

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | debug_stop returned rpc_failure 'The debugger is not running' in design mode, unlike build_cancel which treats nothing-to-cancel as success. |
| Fixed in | uncommitted |
| Defect status | fixed |
| Related | S11-010 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_status` | — | design mode |
| 2 | `debug_stop` | — | success: mode dbgDesignMode, outcome idle or exited (nothing to stop) |
| 3 | `debug_stop` | — | the same no-op result again |

**Expected result**: Stopping with nothing to stop succeeds and reports the design-mode state, as build_cancel does with no build.

**Independent oracle**: Response.
