# S11 Debug execution — functional cases

Start/stop/restart/break/continue/step/run-to, stop identity, no-debug launch.

33 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S11-001](#s11-001--start-break-at-breakpoint-continue-stop) | Start, break at breakpoint, continue, stop | P0 | positive | FX-CONSOLE |
| [S11-002](#s11-002--step-into-over-out) | Step into, over, out | P0 | positive | FX-CONSOLE |
| [S11-003](#s11-003--break-all-and-run-to) | Break all and run-to | P0 | positive | FX-TP |
| [S11-004](#s11-004--stale-stop-identity-is-rejected) | Stale stop identity is rejected | P0 | state | FX-CONSOLE |
| [S11-005](#s11-005--restart-keeps-a-controllable-session) | Restart keeps a controllable session | P0 | positive | FX-CONSOLE |
| [S11-006](#s11-006--start-without-debugging) | Start without debugging | P1 | positive | FX-CONSOLE |
| [S11-007](#s11-007--source-evidence) | Source evidence | P0 | positive | FX-CONSOLE |
| [S11-008](#s11-008--exception-stop-details) | Exception stop details | P0 | positive | FX-CONSOLE |
| [S11-009](#s11-009--exception-settings-read) | Exception settings read | P1 | positive | FX-CONSOLE |
| [S11-010](#s11-010--debugger-operations-in-design-mode) | Debugger operations in design mode | P1 | negative | FX-CONSOLE |
| [S11-011](#s11-011--debug-status-without-and-with-an-operation) | Debug status without and with an operation | P1 | positive | FX-CONSOLE |
| [S11-012](#s11-012--vb-debugging) | VB debugging | P1 | positive | FX-VB |
| [S11-013](#s11-013--f-debugging) | F# debugging | P1 | positive | FX-FS |
| [S11-014](#s11-014--c-debugging) | C++ debugging | P1 | positive | FX-CPP |
| [S11-C001](#s11-c001--exception-exact-pause-evidence-source-location-and-invalidation) | Exception: exact pause evidence source location and invalidation | P0 | positive | FX-CONTRACTS |
| [S11-C002](#s11-c002--runto-a-wrong-process-guard-fails-before-creating-breakpoints-or-resuming) | RunTo: a wrong process guard fails before creating breakpoints or resuming | P0 | positive | FX-CONTRACTS |
| [S11-C003](#s11-c003--runto-exact-target-hit-removes-only-owned-breakpoints) | RunTo: exact target hit removes only owned breakpoints | P0 | positive | FX-CONTRACTS |
| [S11-C004](#s11-c004--runto-an-already-reached-location-returns-without-advancing-again) | RunTo: an already reached location returns without advancing again | P0 | positive | FX-CONTRACTS |
| [S11-C005](#s11-c005--runto-a-caller-breakpoint-at-the-target-is-never-adopted-or-deleted) | RunTo: a caller breakpoint at the target is never adopted or deleted | P0 | positive | FX-CONTRACTS |
| [S11-C006](#s11-c006--runto-an-earlier-caller-breakpoint-is-preserved-and-reported-distinctly) | RunTo: an earlier caller breakpoint is preserved and reported distinctly | P0 | positive | FX-CONTRACTS |
| [S11-C007](#s11-c007--runto-a-timeout-removes-its-breakpoint-and-leaves-execution-running) | RunTo: a timeout removes its breakpoint and leaves execution running | P0 | positive | FX-CONTRACTS |
| [S11-C008](#s11-c008--runto-stale-pause-cannot-issue-another-execution-command) | RunTo: stale pause cannot issue another execution command | P0 | positive | FX-CONTRACTS |
| [S11-C009](#s11-c009--source-active-instruction-checksums-match-exact-disk-and-editor-bytes) | Source: active instruction checksums match exact disk and editor bytes | P0 | positive | FX-CONTRACTS |
| [S11-C010](#s11-c010--source-unsaved-editor-mismatch-remains-distinct-from-matching-disk) | Source: unsaved editor mismatch remains distinct from matching disk | P0 | positive | FX-CONTRACTS |
| [S11-C011](#s11-c011--source-saved-edits-mismatch-the-original-loaded-symbols-without-resuming) | Source: saved edits mismatch the original loaded symbols without resuming | P0 | positive | FX-CONTRACTS |
| [S11-C012](#s11-c012--source-resumed-execution-rejects-the-previous-pause-without-replay) | Source: resumed execution rejects the previous pause without replay | P0 | positive | FX-CONTRACTS |
| [S11-C013](#s11-c013--continue-waits-for-the-next-stop-and-for-the-end-of-the-program) | Continue: waits for the next stop and for the end of the program | P0 | positive | FX-CONTRACTS |
| [S11-C014](#s11-c014--continue-the-end-of-the-wait-leaves-the-program-running) | Continue: the end of the wait leaves the program running | P0 | positive | FX-CONTRACTS |
| [S11-C015](#s11-c015--continue-an-exception-thrown-by-a-library-names-the-calling-line) | Continue: an exception thrown by a library names the calling line | P0 | positive | FX-CONTRACTS |
| [S11-C016](#s11-c016--start-a-failed-build-returns-the-compiler-errors-and-starts-nothing) | Start: a failed build returns the compiler errors and starts nothing | P0 | positive | FX-CONTRACTS |
| [S11-C017](#s11-c017--start-an-error-in-a-project-the-program-does-not-need-is-no-obstacle) | Start: an error in a project the program does not need is no obstacle | P1 | positive | FX-CONTRACTS |
| [S11-C018](#s11-c018--restart-a-failed-build-returns-the-compiler-errors) | Restart: a failed build returns the compiler errors | P1 | negative | FX-CONTRACTS |
| [S11-C019](#s11-c019--start-right-after-a-solution-opened) | Start right after a solution opened | P1 | positive | FX-CPP |
| [S11-C021](#s11-c021--debugging-a-net-framework-program) | Debugging a .NET Framework program | P1 | positive | FX-CONTRACTS |
| [S11-C022](#s11-c022--debugging-across-an-await) | Debugging across an await | P0 | positive | FX-CONTRACTS |

### S11-001 — Start, break at breakpoint, continue, stop

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound |
| 2 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 3 | `debug_start` | — | running |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopId, generation, processId — capture: stopId, generation, processId |
| 5 | `debug_get_mode` | — | break |
| 6 | `debug_status` | — | stopped at the breakpoint line |
| 7 | `debug_continue` | — | running |
| 8 | `debug_stop` | — | design mode |

**Expected result**: Stops exactly at the bound line.

**Independent oracle**: debug_source_evidence and the program's own log.

**Cleanup**: Remove breakpoint. Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-002 — Step into, over, out

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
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
| 5 | `debug_step` | `{"stepKind": "into"}` | inside Double: top frame QaConsole.Program.Double at its opening line |
| 6 | `debug_step` | `{"stepKind": "over"}` | top frame Double at innerLine (${fx.innerLine}) |
| 7 | `debug_step` | `{"stepKind": "out"}` | back in Main at debugLine (${fx.debugLine}), the call not yet assigned |
| 8 | `debug_get_callstack` | `{"maxFrames": 5}` | frame 1 is Main; no Double frame |
| 9 | `debug_stop` | — | design mode |

**Expected result**: Each step lands on the expected function and line.

**Independent oracle**: QaConsole call structure (Main -> Double).

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-003 — Break all and run-to

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_list` | — | no breakpoints or tracepoints in QaTp/Program.cs |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | `debug_break` | — | paused; breakReason manualPause; save the pause identity — capture: stopId, generation, processId |
| 7 | `debug_get_mode` | — | break |
| 8 | fixture action | — | append the line `run 1` to ${fx.gate} while the program is paused (it reads the gate only after it resumes) |
| 9 | `debug_run_to` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "expectedProcessId": "${processId}", "timeoutSeconds": 30}` | stopped at ${fx.program}:${fx.tpLine} with a new stopId; the same processId — capture: stopId, generation |
| 10 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 0: the first visit of the batch |
| 11 | `breakpoint_list` | — | no point left: run-to removed its temporary breakpoint |
| 12 | `debug_continue` | — | running |
| 13 | fixture action | — | wait for the batch's `batch-end` record in ${fx.oracleGlob}: exactly one visit, i = 0 |
| 14 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 15 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: Break All pauses the running program; run-to resumes once and stops exactly at the requested line, leaving no breakpoint.

**Independent oracle**: QaTp oracle (one visit) and the evaluated i.

**Cleanup**: Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-004 — Stale stop identity is rejected

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | state |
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
| 5 | `debug_continue` | — | running |
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the next debugLine hit (i = 1); save its identity as ${newStopId} and ${newGeneration} — capture: newStopId, newGeneration |
| 7 | `debug_get_locals` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | rejected: the setup's stopId (i = 0) is stale; no locals returned |
| 8 | `debug_run_to` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine2}", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "expectedProcessId": "${processId}", "timeoutSeconds": 30}` | rejected as a stale pause (the process id is the current, valid one): the program does not resume |
| 9 | `debug_status` | — | still paused at debugLine with stopId ${newStopId}: nothing moved |
| 10 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${newStopId}", "expectedGeneration": "${newGeneration}"}` | 1: the current pause is intact and its own identity works |
| 11 | `debug_stop` | — | design mode |

**Expected result**: An identity from an earlier stop never acts on a later one; the rejection leaves the current pause untouched.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-005 — Restart keeps a controllable session

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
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
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at debugLine in Main (i = 0) — capture: stopId, generation, processId, firstGeneration=..generation, firstPid=@processId |
| 5 | `debug_restart` | — | accepted; the old process ${processId} ends |
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at debugLine again (the case's breakpoint persists) with a generation higher than ${generation} and a processId different from ${processId}; save them — capture: stopId, generation, processId |
| 7 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 0: a fresh process |
| 8 | `debug_continue` | — | running |
| 9 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the next hit (i = 1) in the restarted process — capture: stopId, generation |
| 10 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 1 |
| 11 | `debug_stop` | — | design mode |

**Expected result**: A restarted session pauses again at the case's breakpoint and accepts continue and stop.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-006 — Start without debugging

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `debug_start_without_debugging` | — | success: QaConsole started outside the debugger |
| 3 | fixture action | — | a new `start` record in ${fx.consoleOracle}; save its pid as ${appPid} |
| 4 | `process_list_local` | — | QaConsole with id ${appPid}, not marked isBeingDebugged |
| 5 | `process_list_debugged` | — | does not contain ${appPid} |
| 6 | `debug_get_mode` | — | design mode: no debug session |
| 7 | fixture action | — | within 10 s the oracle has this run's `end` record (20 visits) and pid ${appPid} has exited |

**Expected result**: The program runs to completion without the debugger.

**Independent oracle**: QaConsole oracle (start, 20 visits, end).

**Cleanup**: If pid ${appPid} still exists, stop exactly that process. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-007 — Source evidence

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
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
| 5 | `debug_source_evidence` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "expectedProcessId": "${processId}", "includeChecksums": true}` | file, line, checksum match |
| 6 | `debug_stop` | — | design mode |

**Expected result**: Checksum equals the on-disk source hash.

**Independent oracle**: Hash the file.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-008 — Exception stop details

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `exception_settings_get` | `{"exceptionName": "System.InvalidOperationException"}` | save breakOnThrown as ${wasThrown} — capture: wasThrown, wasThrown=["System.InvalidOperationException"].breakWhenThrown |
| 2 | `exception_settings_set` | `{"exceptionName": "System.InvalidOperationException", "breakOnThrown": true}` | set |
| 3 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 4 | `debug_start` | — | running |
| 5 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at throwLine (${fx.throwLine}) with breakReason exception, after the loop's 20 visits — capture: stopId, generation |
| 6 | `debug_exception` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | type System.InvalidOperationException, a description containing "qa-throw", a thrown (not unhandled) notification |
| 7 | `debug_stop` | — | design mode |

**Expected result**: Breaks on the thrown exception with its type and message.

**Independent oracle**: QaConsole source (throwLine) and oracle (20 visits, no `caught` yet).

**Cleanup**: exception_settings_set(System.InvalidOperationException, breakOnThrown=${wasThrown}), then exception_settings_get shows it. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-009 — Exception settings read

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Related | S19 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `exception_settings_get` | `{"exceptionName": "System.InvalidOperationException"}` | current setting |
| 2 | `exception_settings_get` | — | CLR group listed |

**Expected result**: Settings round-trip; CLR group found in any display language.

### S11-010 — Debugger operations in design mode

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `debug_get_mode` | — | design mode (the precondition this case tests) |
| 2 | `debug_continue` | — | rejected: the debugger is not running |
| 3 | `debug_step` | `{"stepKind": "over"}` | rejected: the debugger is not running |
| 4 | `debug_get_mode` | — | still design mode: nothing was started |

**Expected result**: Wrong-state calls are rejected without side effects. debug_stop in design mode is REG-028 (open).

### S11-011 — Debug status without and with an operation

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound |
| 3 | `debug_start` | — | debugger state (mode run or break); no operationId: an ordinary launch is not a pending operation |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at debugLine — capture: stopId, generation |
| 5 | `debug_status` | — | mode break, the same stopId, breakReason breakpoint |
| 6 | `debug_status` | `{"operationId": "qa-no-such-operation"}` | rejected: "Unknown or expired operationId. Completed operations are retained for 10 minutes…" |
| 7 | `debug_stop` | — | design mode |
| 8 | `debug_status` | — | design mode; no pause identity |

**Expected result**: debug_status reports an ordinary launch's lifecycle directly; an unknown operationId is rejected, never guessed. Operation ids from a modal-blocked command are covered by S16-001.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-012 — VB debugging

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.vbProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.vbFile}", "line": "${fx.vbLoopLine}", "groupName": "${case.group}"}` | bound |
| 3 | fixture action | — | create ${fx.vbGate} if missing (gated mode) |
| 4 | `debug_start` | — | running |
| 5 | fixture action | — | wait for the `ready` record in ${fx.vbOracleGlob}, then append `run 1` to ${fx.vbGate} |
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at ${fx.vbFile}:${fx.vbLoopLine} — capture: stopId, generation |
| 7 | `debug_evaluate` | `{"expression": "items.Count", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | VB evaluation: the List(Of Integer) count |
| 8 | `debug_stop` | — | design mode |

**Expected result**: The VB engine stops at its line and evaluates VB expressions.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-013 — F# debugging

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FS |
| Languages / cultures | fsharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.fsProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.fsFile}", "line": "${fx.fsLine}", "groupName": "${case.group}"}` | bound |
| 3 | `debug_start` | — | running |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at ${fx.fsFile}:${fx.fsLine} with i = 0 — capture: stopId, generation |
| 5 | `debug_evaluate` | `{"expression": "total", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 0 (F# mutable local) |
| 6 | `debug_stop` | — | design mode |

**Expected result**: The F# engine stops at its line and evaluates its locals.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-014 — C++ debugging

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CPP |
| Languages / cultures | cpp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.cppProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.cppFile}", "line": "${fx.cppLine}", "groupName": "${case.group}"}` | bound |
| 3 | `debug_start` | — | running |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at ${fx.cppFile}:${fx.cppLine} with i = 0 — capture: stopId, generation |
| 5 | `debug_evaluate` | `{"expression": "total", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 0 (native engine) |
| 6 | `debug_stop` | — | design mode |

**Expected result**: The native engine stops at its line and evaluates its locals. Blocked, not passed, when the fixture's C++ workload is missing (record the prerequisite as evidence).

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S11-C001 — Exception: exact pause evidence source location and invalidation

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/ExceptionContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/ExceptionContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Exact exception setting was not available for reversible fixture setup.
- Could not enable controlled first-chance break.
- Controlled throw did not produce an exception pause.
- No exact exception notification was captured.
- Raw exception message was not preserved.
- An unsupported exception code was substituted with zero.
- First-chance evidence guessed future handling.
- Throwing thread source evidence does not match the controlled managed throw.
- Recovery breakpoint was not reached.
- Previous exception leaked into an ordinary pause.
- Exception inspection accepted a stale pause.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C002 — RunTo: a wrong process guard fails before creating breakpoints or resuming

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/RunToTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/RunToTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Wrong-process run-to mutated debugger state or created artifacts.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C003 — RunTo: exact target hit removes only owned breakpoints

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/RunToTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/RunToTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Run-to did not verify its target.
- Run-to did not return a new pause at the requested location.
- An existing fixture breakpoint was removed.
- A temporary owned breakpoint remained.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C004 — RunTo: an already reached location returns without advancing again

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/RunToTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/RunToTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Run-to advanced past an already reached target.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C005 — RunTo: a caller breakpoint at the target is never adopted or deleted

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/RunToTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/RunToTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- A caller breakpoint at the same target was changed, deleted, or prevented an independently owned run-to.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C006 — RunTo: an earlier caller breakpoint is preserved and reported distinctly

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/RunToTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/RunToTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Run-to hid an earlier unrelated stop or failed its cleanup.
- Run-to removed caller-owned breakpoints.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C007 — RunTo: a timeout removes its breakpoint and leaves execution running

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/RunToTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/RunToTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Run-to timeout claimed success, stopped the target, or left an owned breakpoint.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C008 — RunTo: stale pause cannot issue another execution command

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/RunToTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/RunToTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- A stale pause changed execution.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C009 — Source: active instruction checksums match exact disk and editor bytes

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/SourceEvidenceContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/SourceEvidenceContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- No engine-supplied source checksum was captured at the expected location.
- Baseline source did not match the loaded symbols.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C010 — Source: unsaved editor mismatch remains distinct from matching disk

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/SourceEvidenceContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/SourceEvidenceContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Unsaved source was hidden by disk-only or filename evidence.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C011 — Source: saved edits mismatch the original loaded symbols without resuming

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/SourceEvidenceContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/SourceEvidenceContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Saved source mismatch was not exposed against the unchanged pause.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C012 — Source: resumed execution rejects the previous pause without replay

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S11_Debugger/SourceEvidenceContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/SourceEvidenceContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Stale source inspection was accepted or silently rebound.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S11-C013 — Continue: waits for the next stop and for the end of the program

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `build_solution`, `debug_continue`, `debug_start`, `debug_status`, `debug_wait_for_break`, `document_write` |
| Execution | auto |
| C# test | [S11_Debugger/ContinueContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/ContinueContractTests.cs) |

**Procedure**

1. Pause a program at a breakpoint whose next breakpoint is three seconds away.
2. Continue twice.

**Expected result**: The first call returns the new stop with its line, function and `stopId`. The second returns `exited` in design mode, without a location.

### S11-C014 — Continue: the end of the wait leaves the program running

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `build_solution`, `debug_break`, `debug_continue`, `debug_start`, `debug_status`, `debug_wait_for_break`, `document_write` |
| Execution | auto |
| C# test | [S11_Debugger/ContinueContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/ContinueContractTests.cs) |

**Procedure**

1. Pause a program that never ends.
2. Continue with a negative timeout, with 1 second and with 0.

**Expected result**: The negative timeout is refused and moves nothing. After 1 second the reply is `timedOut`, with 0 it is `running`, and the program runs on in both cases.

### S11-C015 — Continue: an exception thrown by a library names the calling line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `build_solution`, `debug_continue`, `debug_start`, `debug_wait_for_break`, `document_write` |
| Execution | auto |
| C# test | [S11_Debugger/ContinueContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/ContinueContractTests.cs) |

**Procedure**

1. Pause a program before a line that makes a library throw.
2. Continue.

**Expected result**: The stop is an exception and names the line that called the library.

### S11-C016 — Start: a failed build returns the compiler errors and starts nothing

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `debug_start`, `debug_status`, `debug_wait_for_break`, `dialog_list`, `document_write` |
| Execution | auto |
| C# test | [S11_Debugger/StartBuildContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/StartBuildContractTests.cs) |

**Procedure**

1. Break the program's code and start debugging.
2. Correct it and start again.

**Expected result**: The first start is refused with the compiler error and its line, and opens no dialog. The second builds by itself and reaches the breakpoint.

### S11-C017 — Start: an error in a project the program does not need is no obstacle

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `debug_start`, `debug_wait_for_break`, `document_write`, `solution_add_project` |
| Execution | auto |
| C# test | [S11_Debugger/StartBuildContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/StartBuildContractTests.cs) |

**Procedure**

1. Add another project that does not compile.
2. Start the program, which does not need that project.

**Expected result**: The program starts and reaches its breakpoint.

### S11-C018 — Restart: a failed build returns the compiler errors

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `debug_restart`, `debug_start`, `debug_status`, `debug_wait_for_break`, `dialog_list`, `document_write` |
| Execution | auto |
| C# test | [S11_Debugger/StartBuildContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/StartBuildContractTests.cs) |

**Procedure**

1. Start the program and pause it.
2. Add a source file that does not compile to its folder and restart.

**Expected result**: The restart returns the compiler error, opens no dialog and starts nothing. The previous session has ended.

### S11-C019 — Start right after a solution opened

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CPP |
| Tools | `debug_start`, `debug_stop`, `solution_close`, `solution_open` |
| Execution | auto |
| C# test | [S11_Debugger/EarlyStartTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/EarlyStartTests.cs) |

**Procedure**

1. Start the C++ program once, which builds it, and stop it.
2. Close the solution, open it again and call `debug_start` at once.
3. Stop, and repeat this twice.

**Expected result**: Every `debug_start` works.

### S11-C020 — F# breakpoint after a solution was closed while loading

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FS |
| Tools | `breakpoint_set`, `solution_close`, `solution_open` |
| Execution | auto |
| C# test | [S11_Debugger/LanguageTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/LanguageTests.cs) |

**Procedure**

1. Close the solution and open it again, three times without a pause.
2. Set a breakpoint in the F# program at once.

**Expected result**: The breakpoint is set. The F# editor used to lose a solution that was closed early in its load and refused every line until Visual Studio was restarted.

**Cleanup**: Remove the case's own breakpoint group.

### S11-C021 — Debugging a .NET Framework program

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `build_solution`, `debug_continue`, `debug_evaluate`, `debug_start`, `debug_step`, `debug_wait_for_break`, `module_list`, `solution_open`, `tracepoint_data`, `tracepoint_set` |
| Execution | auto |
| C# test | [S11_Debugger/NetFrameworkContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/NetFrameworkContractTests.cs) |

**Procedure**

1. Open a solution with a program for `net472`, and set a breakpoint and a tracepoint.
2. Start it. At the stop, read the locals, the version of the runtime and the modules. Step twice, then continue.

**Expected result**: The program runs on .NET Framework and stops at its breakpoint. Locals, symbols, steps and the record of the tracepoint are right, and continue reports the end of the program.

### S11-C022 — Debugging across an await

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `build_solution`, `debug_continue`, `debug_evaluate`, `debug_exception`, `debug_get_callstack`, `debug_get_threads`, `debug_start`, `debug_step`, `debug_wait_for_break`, `document_write`, `exception_settings_set`, `thread_get_callstack` |
| Execution | auto |
| C# test | [S11_Debugger/AsyncContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S11_Debugger/AsyncContractTests.cs) |

**Procedure**

1. Stop at a statement that awaits a method, read the call stack, and step over the statement.
2. Continue to a breakpoint after the `await` in a method that a second method awaits, which `Main` awaits. Read the call stack with both tools.
3. Stop on an exception that an awaited method throws after its own `await`, then continue to the last statement.

**Expected result**: The step ends at the next statement, with the result of the task. The call stack shows the method and that it goes on after an `await`. `awaitedBy` lists the two awaiting methods, nearest first, each at its `await`; before the first `await` it is absent. The exception has its own message and line, and the program catches it.
