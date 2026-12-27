# SMK Smoke — smoke cases

Fast end-to-end check across all features.

15 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [SMK-001](#smk-001--endpoint-health-and-candidate-identity) | Endpoint health and candidate identity | P0 | positive | FX-FULL |
| [SMK-002](#smk-002--guides-load) | Guides load | P0 | positive | FX-FULL |
| [SMK-003](#smk-003--owned-session-is-listed-and-routable) | Owned session is listed and routable | P0 | positive | FX-FULL |
| [SMK-004](#smk-004--solution-and-projects) | Solution and projects | P0 | positive | FX-FULL |
| [SMK-005](#smk-005--read-and-navigate-a-document) | Read and navigate a document | P0 | positive | FX-FULL |
| [SMK-006](#smk-006--search) | Search | P0 | positive | FX-FULL |
| [SMK-007](#smk-007--safe-edit-preview-and-reject) | Safe edit preview and reject | P0 | positive | FX-FULL |
| [SMK-008](#smk-008--waited-build-with-diagnostics) | Waited build with diagnostics | P0 | positive | FX-FULL |
| [SMK-009](#smk-009--output-pane-writeread) | Output pane write/read | P0 | positive | FX-FULL |
| [SMK-010](#smk-010--tests-run) | Tests run | P0 | positive | FX-FULL |
| [SMK-011](#smk-011--debug-break-inspect-stop) | Debug: break, inspect, stop | P0 | positive | FX-FULL |
| [SMK-012](#smk-012--tracepoint-collect-and-remove) | Tracepoint collect and remove | P0 | positive | FX-FULL |
| [SMK-013](#smk-013--desktop-ui-snapshot-mcp-wu) | Desktop UI snapshot (/mcp-wu) | P0 | positive | FX-WINFORMS |
| [SMK-014](#smk-014--web-connect-mcp-wu) | Web connect (/mcp-wu) | P0 | positive | FX-WEB |
| [SMK-015](#smk-015--nothing-left-behind) | Nothing left behind | P0 | positive | FX-FULL |

### SMK-001 — Endpoint health and candidate identity

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_ping` | — | responds |
| 2 | `netvs_doctor` | — | all checks pass; version equals the candidate |

**Expected result**: Endpoint is the candidate build on the expected channel.

**Independent oracle**: Installed DLL SHA-256 equals the candidate's.

### SMK-002 — Guides load

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `netvs_get_best_practices` | — | guide list |
| 2 | `get_help` | `{"compact": true}` | tool list |

**Expected result**: Guides and help respond.

### SMK-003 — Owned session is listed and routable

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_list_sessions` | — | owned session with PID |
| 2 | `solution_info` | — | ${fx.solutionName} |

**Expected result**: Explicit route reaches the owned session.

**Independent oracle**: PID matches the launched devenv.

### SMK-004 — Solution and projects

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `project_list` | — | all fixture projects |
| 2 | `project_info` | `{"projectName": "${fx.consoleProject}"}` | framework and output type |

**Expected result**: Project data matches the solution.

### SMK-005 — Read and navigate a document

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_read` | `{"path": "${fx.program}", "startLine": 1, "lineCount": 10}` | disk lines 1-10 |
| 2 | `document_outline` | `{"documentPath": "${fx.program}"}` | members |
| 3 | `code_go_to_definition` | `{"documentPath": "${fx.program}", "line": "${fx.callLine}", "column": "${fx.callColumn}"}` | declaration |

**Expected result**: Text and locations are exact.

**Independent oracle**: Disk file.

### SMK-006 — Search

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `find_in_files` | `{"query": "${fx.searchText}", "maxResults": 10}` | hits |

**Expected result**: Hit count equals ripgrep.

### SMK-007 — Safe edit preview and reject

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `edit_preview` | `{"operation": "insert", "path": "${fx.program}", "line": 1, "column": 1, "text": "// smoke\n"}` | pending — capture: editId |
| 2 | `edit_reject` | `{"editId": "${editId}"}` | rejected |

**Expected result**: File hash unchanged.

**Independent oracle**: SHA-256 before/after.

### SMK-008 — Waited build with diagnostics

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_solution` | `{"waitForBuildToFinish": true}` | completed, 0 errors |
| 2 | `errors_list` | — | no errors |
| 3 | `output_read` | `{"paneName": "Build"}` | this build's summary |

**Expected result**: Build succeeds and its summary is readable.

### SMK-009 — Output pane write/read

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_write` | `{"paneName": "QA Smoke", "text": "SMOKE-MARKER"}` | — |
| 2 | `output_read` | `{"paneName": "QA Smoke"}` | ends with SMOKE-MARKER |
| 3 | `output_clear` | `{"paneName": "QA Smoke"}` | — |

**Expected result**: Write is readable immediately.

### SMK-010 — Tests run

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_run_and_get_results` | `{"projectName": "${fx.testsProject}"}` | known pass/fail/skip counts |

**Expected result**: Counts equal the fixture design.

### SMK-011 — Debug: break, inspect, stop

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "smoke"}` | — |
| 2 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 3 | `debug_start` | — | — |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stop identity — capture: stopId, generation |
| 5 | `debug_get_locals` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | fixture locals |
| 6 | `debug_evaluate` | `{"expression": "counter", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | known value |
| 7 | `debug_stop` | — | — |
| 8 | `breakpoint_group_remove` | `{"groupName": "smoke"}` | — |

**Expected result**: Stops on the line; values deterministic.

**Cleanup**: Group removed; design mode. Remove the case's own points, per session: breakpoint_group_remove(groupName=smoke) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### SMK-012 — Tracepoint collect and remove

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "message": "i={i}", "groupName": "smoke-tp"}` | — |
| 2 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 3 | `debug_start` | — | running |
| 4 | fixture action | — | wait (max 30 s) for a new `end` record in ${fx.consoleOracle}: the loop made its 20 visits and the program exited |
| 5 | `tracepoint_data` | `{"groupName": "smoke-tp", "maxRecords": 500}` | 20 records, i = 0..19 |
| 6 | fixture action | — | compare with the oracle: one record per `visit` record of this run, same i |
| 7 | `debug_status` | — | design mode |
| 8 | `tracepoint_remove` | `{"groupName": "smoke-tp"}` | — |
| 9 | `tracepoint_data_clear` | `{"groupName": "smoke-tp"}` | — |

**Expected result**: Records equal loop iterations.

**Independent oracle**: Fixture iteration count.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=smoke-tp) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=smoke-tp) then tracepoint_data(groupName=smoke-tp) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### SMK-013 — Desktop UI snapshot (/mcp-wu)

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WINFORMS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWinForms owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWinForms/oracle-winforms-<pid>.jsonl; its pid becomes `${fx.appPid}` and `${fx.winformsPid}`; dropX/dropY come from the ready record; record its start time as ${appStart} |
| 2 | `ui_snapshot` | `{"target": "${fx.appPid}"}` | one line per top-level window: pid=${fx.appPid}; hwnd=<handle>; title="QA WinForms Fixture"; bounds=x,y,w,h; windowCount matches the lines; no element ids or selectors (ui_snapshot lists windows only) |
| 3 | `ui_get_element` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | the CountButton element |
| 4 | `ui_click` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | counter +1 |

**Expected result**: Click lands on the target.

**Independent oracle**: Fixture counter.

**Cleanup**: Close the case's own QaWinForms (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### SMK-014 — Web connect (/mcp-wu)

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WEB |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | the dedicated CDP browser of this run is listening on ${run.cdpEndpoint} and has a tab whose url contains ${fx.webUrl}; open one there if missing. Never use the user's own browser |
| 2 | `web_connect` | `{"target": "${run.cdpEndpoint}", "url": "${fx.webUrl}"}` | backend=cdp; url contains ${fx.webUrl}; no requestedUrlMatched=false (the precondition tab was found) |
| 3 | `web_js_execute` | `{"text": "window.__qaStale = true; 'marked'"}` | 'marked' (the current document is now stale) |
| 4 | `web_navigate` | `{"url": "${fx.webUrl}"}` | navigation to ${fx.webUrl} requested |
| 5 | `web_js_execute` | `{"text": "new Promise((ok, fail) => { const t0 = Date.now(); (function poll() { if (!window.__qaStale && document.readyState === 'complete' && (document.getElementById('status')?.textContent === 'ready')) ok('ready'); else if (Date.now() - t0 > 15000) fail(new Error('not ready: ' + document.readyState + ' ' + location.href)); else setTimeout(poll, 100); })(); })"}` | 'ready' (${fx.webUrl} loaded and initialized) within 15 s; if it fails only because the navigation destroyed the page context, run it again (at most 3 times) |
| 6 | `web_dom_query` | `{"selector": "#counter"}` | element |
| 7 | `web_disconnect` | — | success |
| 8 | `web_status` | — | connected=False; backend=browser-shell-uia; target and url empty |

**Expected result**: Dedicated browser reachable.

### SMK-015 — Nothing left behind

| Field | Value |
|---|---|
| Area | Smoke |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_list` | — | no test breakpoints |
| 2 | `edit_list_pending` | — | empty |
| 3 | `debug_get_mode` | — | design |

**Expected result**: Smoke run leaves no state.
