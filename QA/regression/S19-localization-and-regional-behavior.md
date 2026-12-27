# S19 Localization and regional behavior — regression cases

Non-English VS display languages, extension UI translations, regional formats.

3 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-010](#reg-010--english-panewindow-names-in-a-localized-vs) | English pane/window names in a localized VS | P0 | regression | FX-LOCALE |
| [REG-011](#reg-011--exception-settings-in-a-localized-vs) | Exception settings in a localized VS | P0 | regression | FX-LOCALE |
| [REG-012](#reg-012--localized-hot-reload-refusal) | Localized Hot Reload refusal | P0 | regression | FX-LOCALE |

### REG-010 — English pane/window names in a localized VS

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | ja-JP, de-DE, ru-RU, zh-CN |
| Execution | auto |
| Guards defect | Output panes and tool windows were not found by English name in a localized VS. |
| Fixed in | 71fab58 |
| Defect status | fixed |
| Related | S19-001 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_read` | `{"paneName": "Build"}` | — |
| 2 | `window_activate` | `{"caption": "Solution Explorer"}` | — |

**Expected result**: Both resolve in ja-JP, de-DE, ru-RU and zh-CN.

**Independent oracle**: Localized captions in window_list.

### REG-011 — Exception settings in a localized VS

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | ja-JP, ru-RU |
| Execution | auto |
| Guards defect | The CLR exception group was looked up by its English title. |
| Fixed in | 71fab58 |
| Defect status | fixed |
| Related | S19-002 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `exception_settings_set` | `{"exceptionName": "System.InvalidOperationException", "breakOnThrown": true}` | — |
| 2 | `exception_settings_get` | `{"exceptionName": "System.InvalidOperationException"}` | breakOnThrown true |

**Expected result**: Setting applies in a localized VS.

**Independent oracle**: Exception Settings window.

### REG-012 — Localized Hot Reload refusal

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | de-DE, fr-FR, ja-JP |
| Execution | auto |
| Guards defect | Hot Reload 'not available' errors were not recognized when the command name was in localized quotes. |
| Fixed in | 71fab58 |
| Defect status | fixed |
| Related | S19-002 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.consoleProgram}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound |
| 3 | `debug_start` | — | outcome running; no Hot Reload initialization warning — capture: generation |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | stopped at debugLine (i = 0) — capture: stopId |
| 5 | `debug_hot_reload_apply` | — | a no-edit apply may succeed as a no-op or return VS's localized no-change refusal; it must not invalidate the baseline or claim the debugger is not running; other errors remain failures |
| 6 | `debug_status` | — | still in break mode with the same stopId and generation |
| 7 | `editor_replace` | `{"path": "${fx.consoleProgram}", "startLine": "${fx.editLine}", "startColumn": 1, "endLine": "${fx.editLine}", "endColumn": 1, "text": "            hot = 2;\n"}` | inserted before the editLine comment |
| 8 | `debug_hot_reload_apply` | — | applied: the baseline remains valid after the no-edit command |
| 9 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | the case's point removed |
| 10 | `debug_continue` | — | running |
| 11 | fixture action | — | wait for the `end` record in ${fx.consoleOracle}; every `visit` record after the first has hot = 2 |
| 12 | `debug_status` | — | design mode |

**Expected result**: The localized refusal during baseline priming is retried, so an apply after an edit succeeds in every language.

**Independent oracle**: QaConsole oracle (hot = 2); unit tests HotReloadBaselineTests.

**Cleanup**: Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed. Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.
