# S19 Localization and regional behavior — functional cases

Non-English VS display languages, extension UI translations, regional formats.

7 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S19-001](#s19-001--panes-and-tool-windows-by-english-name-in-a-localized-vs) | Panes and tool windows by English name in a localized VS | P0 | positive | FX-LOCALE |
| [S19-002](#s19-002--exception-settings-and-hot-reload-in-a-localized-vs) | Exception settings and Hot Reload in a localized VS | P0 | positive | FX-LOCALE |
| [S19-003](#s19-003--build-summary-detection-in-a-localized-vs) | Build summary detection in a localized VS | P0 | positive | FX-LOCALE |
| [S19-004](#s19-004--every-translation-key-is-present) | Every translation key is present | P1 | positive | FX-LOCALE |
| [S19-005](#s19-005--debuggee-culture-and-turkish-casing-in-group-names) | Debuggee culture and Turkish casing in group names | P1 | positive | FX-LOCALE |
| [S19-006](#s19-006--unit-tests-under-non-english-cultures) | Unit tests under non-English cultures | P0 | positive | FX-NONE |
| [S19-007](#s19-007--write-and-clear-a-pane-by-english-name-in-a-localized-vs) | Write and clear a pane by English name in a localized VS | P1 | positive | FX-LOCALE |

### S19-001 — Panes and tool windows by English name in a localized VS

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | ja-JP, de-DE, ru-RU, zh-CN, zh-TW, tr-TR, fr-FR, es-ES, it-IT, ko-KR, pl-PL, pt-BR, cs-CZ |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_read` | `{"paneName": "Build"}` | localized Build pane |
| 2 | `output_read` | `{"paneName": "Debug"}` | localized Debug pane |
| 3 | `window_activate` | `{"caption": "Solution Explorer"}` | localized Solution Explorer |
| 4 | `toolwindow_show` | `{"caption": "Error List"}` | localized Error List |

**Expected result**: Well-known English names work in every display language.

### S19-002 — Exception settings and Hot Reload in a localized VS

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | ja-JP, de-DE, ru-RU, zh-CN, zh-TW, tr-TR, fr-FR, es-ES, it-IT, ko-KR, pl-PL, pt-BR, cs-CZ |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `exception_settings_get` | — | CLR group found by content |
| 2 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 3 | `breakpoint_set` | `{"documentPath": "${fx.consoleProgram}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound |
| 4 | `debug_start` | — | outcome running; no Hot Reload initialization warning — capture: generation |
| 5 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | stopped at debugLine (i = 0) — capture: stopId |
| 6 | `debug_hot_reload_apply` | — | a no-edit apply may succeed as a no-op or return VS's localized no-change refusal; it must not invalidate the baseline or claim the debugger is not running; other errors remain failures |
| 7 | `debug_status` | — | still in break mode with the same stopId and generation |
| 8 | `editor_replace` | `{"path": "${fx.consoleProgram}", "startLine": "${fx.editLine}", "startColumn": 1, "endLine": "${fx.editLine}", "endColumn": 1, "text": "            hot = 2;\n"}` | inserted before the editLine comment |
| 9 | `debug_hot_reload_apply` | — | applied: the baseline remains valid after the no-edit command |
| 10 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | the case's point removed |
| 11 | `debug_continue` | — | running |
| 12 | fixture action | — | wait for the `end` record in ${fx.consoleOracle}; every `visit` record after the first has hot = 2 |
| 13 | `debug_status` | — | design mode |

**Expected result**: Localized group/command names do not break the tools: a no-edit apply may succeed, the actual edit is applied, and any no-change refusal reports VS's own localized message without invalidating the baseline.

**Independent oracle**: QaConsole oracle: hot = 2 after the apply.

**Cleanup**: Undo the inserted line (document_read to confirm the file matches its bound SHA-256); remove the case group. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed. Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S19-003 — Build summary detection in a localized VS

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | ja-JP, de-DE, ru-RU, zh-CN, zh-TW, tr-TR, fr-FR, es-ES, it-IT, ko-KR, pl-PL, pt-BR, cs-CZ |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_solution` | `{"waitForBuildToFinish": true}` | — |
| 2 | `output_read` | `{"paneName": "Build"}` | localized summary present |

**Expected result**: Waited builds include the localized summary.

### S19-004 — Every translation key is present

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | ja-JP, de-DE, ru-RU, zh-CN, zh-TW, tr-TR, fr-FR, es-ES, it-IT, ko-KR, pl-PL, pt-BR, cs-CZ, en-US, fallback |
| Execution | auto; wording and layout by hand |

**Procedure**

1. Compare the text keys that the interface uses with the texts of every shipped language.
2. Wording and layout are not covered by the test. A person looks at them: nothing is clipped, and every page, the status bar and the menus are translated.

**Expected result**: Every text key is defined and has a text in every language.

**Independent oracle**: The resource files.

### S19-005 — Debuggee culture and Turkish casing in group names

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | tr-TR, de-DE |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | in the run copy, set QaTp's launch profile commandLineArgs to `P1 tr-TR` (QaTp takes its culture from the second argument; tr-TR writes 0,5 for one half). Restore `P1` in cleanup |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "groupName": "${case.group}"}` | bound |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `culture` and then `run 1` to ${fx.gate}; do not wait for batch-end: the program stops at the breakpoint |
| 8 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | stopped at tpLine with i = 0 — capture: stopId, generation |
| 9 | fixture action | — | the `culture` record in ${fx.oracleGlob} says culture tr-TR and dbl "0,5" |
| 10 | `debug_evaluate` | `{"expression": "dbl.ToString()", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | "0,5": the call runs in the debuggee under tr-TR |
| 11 | `debug_evaluate` | `{"expression": "dbl", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | VS's own display of the double, identical to immediate_execute `dbl` at this stop — capture: dblDisplay=expression.dbl |
| 12 | `debug_status` | — | the raw response under tr-TR: stopId is a JSON string equal to the captured ${stopId} byte for byte (opaque: compared, never parsed); generation, executionSequence and any process or thread id fields are JSON numbers (no quotes, no group separators, no decimal comma); timestamps are ISO 8601 |
| 13 | `immediate_execute` | `{"statement": "dbl"}` | the same text as the debug_evaluate display |
| 14 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "groupName": "qa-İ-s19005"}` | bound in a group with a dotted capital I |
| 15 | `breakpoint_group_list` | `{"groupName": "qa-İ-s19005"}` | 1 point |
| 16 | `breakpoint_group_list` | `{"groupName": "QA-İ-S19005"}` | 1 point: ASCII letters match case-insensitively |
| 17 | `breakpoint_group_list` | `{"groupName": "qa-i-s19005"}` | no points: ordinal rules never equate İ with i (tr-TR casing would) |
| 18 | `breakpoint_group_list` | `{"groupName": "qa-I-s19005"}` | no points: İ is not I either |
| 19 | `breakpoint_group_remove` | `{"groupName": "qa-İ-s19005"}` | removed |
| 20 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | removed |
| 21 | `debug_continue` | — | running |
| 22 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 23 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: Debuggee formatting follows its own culture; protocol values stay invariant; group names use ordinal casing.

**Independent oracle**: QaTp culture record; immediate window.

**Cleanup**: Restore the launch profile's commandLineArgs to `P1`; remove group qa-İ-s19005 and the case group. Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=qa-İ-s19005) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S19-006 — Unit tests under non-English cultures

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-NONE |
| Languages / cultures | csharp |
| Execution | automated-unit |

**Procedure**

1. For each culture in tr-TR, ja-JP, de-DE: set NETVSMCP_TEST_CULTURE=<culture>.
2. dotnet test tests/NetVsMcp.Broker.Tests -c Debug --logger trx; same for NetVsMcp.Hosting.Tests and NetVsMcp.Vsix.Tests.
3. Pass: every project reports failed=0 and the TestCulture check confirms the culture was in effect. Keep the TRX files.

**Expected result**: All three test projects pass with NETVSMCP_TEST_CULTURE=tr-TR, ja-JP, de-DE.

**Independent oracle**: TRX per culture.

### S19-007 — Write and clear a pane by English name in a localized VS

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Tools | `output_clear`, `output_list_panes`, `output_read`, `output_write` |
| Execution | auto |
| C# test | [S19_Languages/LocalizedVisualStudioTests.cs](../E2E/NetVsMcp.E2E.Tests/S19_Languages/LocalizedVisualStudioTests.cs) |

**Procedure**

1. In a localized Visual Studio, write to the output pane by its English name `Debug`.
2. Read it, clear it and read it again, by the same name.

**Expected result**: No new pane is created. The text appears in the localized pane and is gone after clearing.
