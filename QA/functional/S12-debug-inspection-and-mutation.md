# S12 Debug inspection and mutation — functional cases

Stack, locals, evaluation, expansion, watches, threads, modules, Hot Reload.

39 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S12-001](#s12-001--call-stack-locals-and-frame-selection) | Call stack, locals and frame selection | P0 | positive | FX-CONSOLE |
| [S12-002](#s12-002--evaluate-and-evaluate-many) | Evaluate and evaluate many | P0 | positive | FX-CONSOLE |
| [S12-003](#s12-003--expansion-paging-and-member-paths) | Expansion paging and member paths | P1 | positive | FX-CONSOLE |
| [S12-004](#s12-004--watches) | Watches | P1 | positive | FX-CONSOLE |
| [S12-005](#s12-005--threads-switch-freeze-per-thread-stack) | Threads, switch, freeze, per-thread stack | P1 | positive | FX-CONSOLE |
| [S12-006](#s12-006--parallel-stacks-and-parallel-watch) | Parallel stacks and parallel watch | P1 | positive | FX-CONSOLE |
| [S12-007](#s12-007--modules) | Modules | P1 | positive | FX-CONSOLE |
| [S12-008](#s12-008--set-variable-and-immediate) | Set variable and immediate | P1 | positive | FX-CONSOLE |
| [S12-009](#s12-009--snapshot-and-wait-for-break-include-sets-while-paused) | Snapshot and wait-for-break include sets while paused | P1 | positive | FX-CONSOLE |
| [S12-010](#s12-010--hot-reload-apply) | Hot Reload apply | P0 | positive | FX-CONSOLE |
| [S12-011](#s12-011--tokens-are-not-reused-after-resume) | Tokens are not reused after resume | P0 | state | FX-CONSOLE |
| [S12-012](#s12-012--vb-expression-syntax) | VB expression syntax | P1 | positive | FX-VB |
| [S12-013](#s12-013--wait-for-break-timeout-while-running) | wait-for-break timeout while running | P1 | negative | FX-TP |
| [S12-C001](#s12-c001--debugger-frames-threads-break-reasons-modules-and-symbols) | Debugger: frames, threads, break reasons, modules, and symbols | P0 | positive | FX-CONTRACTS |
| [S12-C002](#s12-c002--debugger-compact-composites-preserve-pause-and-source-evidence) | Debugger: compact composites preserve pause and source evidence | P0 | positive | FX-CONTRACTS |
| [S12-C003](#s12-c003--debugger-stack-locals-evaluations-and-watches-share-exact-caller-identity) | Debugger: stack locals evaluations and watches share exact caller identity | P0 | positive | FX-CONTRACTS |
| [S12-C004](#s12-c004--debugger-stack-and-watch-guards-reject-stale-tokens-without-adding-artifacts) | Debugger: stack and watch guards reject stale tokens without adding artifacts | P0 | positive | FX-CONTRACTS |
| [S12-C005](#s12-c005--debugger-explicit-leaf-identity-does-not-replace-the-selected-caller) | Debugger: explicit leaf identity does not replace the selected caller | P0 | positive | FX-CONTRACTS |
| [S12-C006](#s12-c006--debugger-bounded-expansion-uses-pause-guard-and-child-paging) | Debugger: bounded expansion uses pause guard and child paging | P0 | positive | FX-CONTRACTS |
| [S12-C007](#s12-c007--debugger-selected-frame-metadata-identifies-the-caller) | Debugger: selected frame metadata identifies the caller | P0 | positive | FX-CONTRACTS |
| [S12-C008](#s12-c008--debugger-recursive-frame-selection-is-unique-and-snapshots-preserve-it) | Debugger: recursive frame selection is unique and snapshots preserve it | P0 | positive | FX-CONTRACTS |
| [S12-C009](#s12-c009--debugger-module_list-reports-loaded-symbols-and-process-identity) | Debugger: module_list reports loaded symbols and process identity | P0 | positive | FX-CONTRACTS |
| [S12-C010](#s12-c010--debugger-an-assembly-without-a-pdb-reports-no-loaded-symbols) | Debugger: an assembly without a PDB reports no loaded symbols | P0 | positive | FX-CONTRACTS |
| [S12-C011](#s12-c011--debugger-tool-returns-filtered-modules-and-symbol-diagnostics) | Debugger: $tool returns filtered modules and symbol diagnostics | P0 | positive | FX-CONTRACTS |
| [S12-C012](#s12-c012--debugger-tool-leaves-modules-opt-in) | Debugger: $tool leaves modules opt-in | P0 | positive | FX-CONTRACTS |
| [S12-C013](#s12-c013--debugger-tool-distinguishes-an-unmatched-module-from-missing-symbols) | Debugger: $tool distinguishes an unmatched module from missing symbols | P0 | positive | FX-CONTRACTS |
| [S12-C014](#s12-c014--debugger-tool-rejects-an-invalid-module-pid) | Debugger: $tool rejects an invalid module PID | P0 | positive | FX-CONTRACTS |
| [S12-C015](#s12-c015--debugger-tool-rejects-a-process-outside-the-session) | Debugger: $tool rejects a process outside the session | P0 | positive | FX-CONTRACTS |
| [S12-C016](#s12-c016--debugger-framework-top-frame-returns-an-invalid-evaluation-without-an-rpc-fault) | Debugger: framework top frame returns an invalid evaluation without an RPC fault | P0 | positive | FX-CONTRACTS |
| [S12-C017](#s12-c017--debugger-thread-evaluation-with-explicitframeexplicitframe) | Debugger: thread evaluation with explicitFrame=$explicitFrame | P0 | positive | FX-CONTRACTS |
| [S12-C018](#s12-c018--debugger-thread-scoped-tool-preserves-selection) | Debugger: thread-scoped $tool preserves selection | P0 | positive | FX-CONTRACTS |
| [S12-C019](#s12-c019--debugger-running-snapshots-and-wait-timeouts-omit-modules) | Debugger: running snapshots and wait timeouts omit modules | P0 | positive | FX-CONTRACTS |
| [S12-C020](#s12-c020--debugger-manual-pause-returns-modules-in-the-wait-result) | Debugger: manual pause returns modules in the wait result | P0 | positive | FX-CONTRACTS |
| [S12-C021](#s12-c021--debugger-ended-sessions-omit-snapshot-modules-and-reject-module_list) | Debugger: ended sessions omit snapshot modules and reject module_list | P0 | positive | FX-CONTRACTS |
| [S12-014](#s12-014--hot-reload-changes-a-method-that-has-run-before) | Hot Reload changes a method that has run before | P1 | positive | FX-CONSOLE |
| [S12-015](#s12-015--expansion-pages-cut-by-their-time-budget-skip-no-element) | Expansion pages cut by their time budget skip no element | P1 | positive | FX-CONSOLE |
| [S12-016](#s12-016--hot-reload-reports-a-change-that-visual-studio-rejects) | Hot Reload reports a change that Visual Studio rejects | P1 | negative | FX-CONSOLE |
| [S12-C022](#s12-c022--expansion-the-reply-has-the-tree-of-members-its-next-offset-and-context) | Expansion: the reply has the tree of members, its next offset and context | P1 | positive | FX-CONTRACTS |
| [S12-C023](#s12-c023--stops-a-location-has-the-column-of-the-statement) | Stops: a location has the column of the statement | P2 | positive | FX-CONTRACTS |
| [S12-C024](#s12-c024--snapshot-an-action-is-carried-out-once-before-the-inspection) | Snapshot: an action is carried out once, before the inspection | P0 | positive | FX-CONTRACTS |
| [S12-C025](#s12-c025--hot-reload-applies-a-change-that-another-program-saved) | Hot Reload applies a change that another program saved | P0 | positive | FX-CONSOLE |

### S12-001 — Call stack, locals and frame selection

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

- Paused in Double at innerLine of QaConsole, called from Main (i = 0), set up by the case's first steps.

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.innerLine}", "groupName": "${case.group}"}` | bound — capture: name |
| 3 | `debug_start` | — | running |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at innerLine in Double, called from Main (i = 0) — capture: stopId, generation, processId |
| 5 | `debug_get_callstack` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "maxFrames": 20}` | 1-based frames: frame 1 QaConsole.Program.Double at ${fx.innerLine}, frame 2 QaConsole.Program.Main at ${fx.debugLine}; save the Main frame's index (2) as ${callerFrame} — capture: callerFrame, callerFrame=frames.[1].index |
| 6 | `debug_get_locals` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "stackFrame": 1}` | Double's locals: value = 0, doubled = 0 |
| 7 | `debug_select_frame` | `{"frameIndex": "${callerFrame}"}` | Main selected |
| 8 | `debug_get_locals` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "stackFrame": "${callerFrame}"}` | Main's locals: counter = 0, name = "qa-fixture", i = 0, hot = 1 |
| 9 | `debug_get_locals` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "stackFrame": 0}` | invalid_request: stack frames are 1-based |
| 10 | `debug_stop` | — | design mode |

**Expected result**: Frames are 1-based; values equal the fixture's deterministic state.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-002 — Evaluate and evaluate many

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
| 5 | `debug_evaluate` | `{"expression": "counter", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | known value |
| 6 | `debug_eval_many` | `{"expressions": ["counter", "name.Length", "items.Count"], "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | all values |
| 7 | `debug_evaluate` | `{"expression": "missingSymbol", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | compile error, not a crash |
| 8 | `debug_stop` | — | design mode |

**Expected result**: Values deterministic; errors reported per expression.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-003 — Expansion paging and member paths

| Field | Value |
|---|---|
| Area | Functional |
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
| 5 | `debug_expand` | `{"expression": "items", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "childOffset": 0, "maxChildren": 2, "allowFunctionEvaluation": true}` | root items (Count = 5): children [0] = 1 and [1] = 2 only; nextOffset 2; save it as ${itemsNext} — capture: itemsNext, itemsNext=..nextOffset, page1=$text |
| 6 | `debug_expand` | `{"expression": "items", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "childOffset": "${itemsNext}", "maxChildren": 100, "allowFunctionEvaluation": true}` | children [2] = 3, [3] = 4, [4] = 5 (plus any non-element members such as Raw View); no nextOffset for elements — capture: page2=$text |
| 7 | fixture action | — | the two pages together give exactly [0]..[4] = 1..5, once each, in order |
| 8 | `debug_expand` | `{"expression": "nested", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "maxDepth": 1}` | root nested (QaConsole.Outer) with a child Inner; save Inner's returned memberPath (positive 1-based integers) as ${innerPath} — capture: innerPath |
| 9 | `debug_expand` | `{"expression": "nested", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "memberPath": "${innerPath}", "maxDepth": 1}` | the node Inner (QaConsole.Inner) with children Value = 5 and Label = "inner" |
| 10 | `debug_evaluate` | `{"expression": "nested.Inner.Value", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 5: the same value through an expression |
| 11 | `debug_expand` | `{"expression": "items", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "maxChildren": 101, "allowFunctionEvaluation": true}` | rejected: invalid expansion limits (children 1–100) |
| 12 | `debug_expand` | `{"expression": "nested", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "memberPath": [0]}` | rejected: memberPath indices are positive (1-based) |
| 13 | `debug_status` | — | still paused with the setup's stopId: the rejections changed nothing |
| 14 | `debug_stop` | — | design mode |

**Expected result**: Pages concatenate without loss or duplicates; a returned member path reopens the same node within the pause; invalid limits are rejected.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-004 — Watches

| Field | Value |
|---|---|
| Area | Functional |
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
| 5 | `watch_add` | `{"expression": "counter * 2", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | added with value |
| 6 | `watch_list` | `{"expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | contains the watch |
| 7 | `watch_remove` | `{"expression": "counter * 2"}` | removed |
| 8 | `debug_stop` | — | design mode |

**Expected result**: Watch values refresh on the next stop.

**Cleanup**: Remove test watches. Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-005 — Threads, switch, freeze, per-thread stack

| Field | Value |
|---|---|
| Area | Functional |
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
| 5 | `debug_get_threads` | — | a thread named ${fx.workerThread} and the main thread; save their numeric ids as ${workerThreadId} and ${mainThreadId} — capture: workerThreadId, mainThreadId, workerThreadId=threads.[?name=${fx.workerThread}].id, mainThreadId=threads.[?isCurrent=true].id |
| 6 | `thread_get_callstack` | `{"threadId": "${workerThreadId}"}` | the worker's stack: QaConsole.Program.Worker (Sleep at workerLine) |
| 7 | `thread_switch` | `{"threadId": "${workerThreadId}"}` | current thread is the worker |
| 8 | `thread_switch` | `{"threadId": "${mainThreadId}"}` | back on the main thread (its id from debug_get_threads) |
| 9 | `debug_evaluate` | `{"expression": "QaConsole.Program.WorkerCount", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | a number; save it as ${w1} — capture: w1, w1=expression.["QaConsole.Program.WorkerCount"] |
| 10 | `thread_set_frozen` | `{"threadId": "${workerThreadId}", "frozen": true}` | frozen |
| 11 | `debug_continue` | — | running |
| 12 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the next debugLine hit (about 100 ms later, i = 1) — capture: stopId, generation |
| 13 | `debug_evaluate` | `{"expression": "QaConsole.Program.WorkerCount", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | equal to ${w1}: the frozen worker made no progress |
| 14 | `thread_set_frozen` | `{"threadId": "${workerThreadId}", "frozen": false}` | thawed |
| 15 | `debug_continue` | — | running |
| 16 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the next hit (i = 2) — capture: stopId, generation |
| 17 | `debug_evaluate` | `{"expression": "QaConsole.Program.WorkerCount", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | greater than ${w1}: the thawed worker runs again |
| 18 | `debug_stop` | — | design mode |

**Expected result**: A frozen thread makes no progress during a continue; thawing resumes it.

**Independent oracle**: WorkerCount before and after each interval.

**Cleanup**: Thaw the worker (thread_set_frozen frozen=false) if a step failed while it was frozen. Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-006 — Parallel stacks and parallel watch

| Field | Value |
|---|---|
| Area | Functional |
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
| 5 | `parallel_stacks` | — | grouped stacks for all threads |
| 6 | `parallel_watch` | — | the Parallel Watch window's expressions: none are configured, so an empty object |
| 7 | `debug_stop` | — | design mode |

**Expected result**: All fixture threads appear.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-007 — Modules

| Field | Value |
|---|---|
| Area | Functional |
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
| 5 | `module_list` | `{"includeSymbolLoadInformation": true, "maxItems": 20}` | fixture module with symbols loaded |
| 6 | `module_list` | `{"name": "${fx.consoleProject}"}` | single module |
| 7 | `debug_stop` | — | design mode |

**Expected result**: Symbol state is accurate.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-008 — Set variable and immediate

| Field | Value |
|---|---|
| Area | Functional |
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
| 5 | `debug_set_variable` | `{"name": "counter", "value": "42"}` | set |
| 6 | `debug_evaluate` | `{"expression": "counter", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 42 |
| 7 | `immediate_execute` | `{"statement": "counter = 7"}` | executed |
| 8 | `debug_evaluate` | `{"expression": "counter", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 7 |
| 9 | `breakpoint_group_enable` | `{"groupName": "${case.group}", "enabled": false}` | disable the case's stopping point before observing program output |
| 10 | `debug_continue` | — | running |
| 11 | `debug_stop` | — | design mode |

**Expected result**: Mutations take effect exactly once.

**Independent oracle**: Program output after continue.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-009 — Snapshot and wait-for-break include sets while paused

| Field | Value |
|---|---|
| Area | Functional |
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
| 5 | `debug_snapshot` | `{"include": ["callstack", "locals", "threads"], "watchExpressions": ["counter"], "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | requested sections only |
| 6 | `debug_wait_for_break` | `{"include": ["locals"], "timeoutSeconds": 5, "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | returns the existing pause at once (it never resumes): same stopId and generation; locals only, no call stack |
| 7 | `debug_wait_for_break` | `{"include": [], "timeoutSeconds": 5}` | state only: the same stop, no sections |
| 8 | `debug_status` | — | still paused at the same stopId |
| 9 | `debug_stop` | — | design mode |

**Expected result**: Snapshot and wait-for-break return exactly the requested sections of the current pause.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-010 — Hot Reload apply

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
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound |
| 3 | `debug_start` | — | outcome running — capture: generation |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | stopped at debugLine (i = 0) — capture: stopId |
| 5 | `editor_replace` | `{"path": "${fx.program}", "startLine": "${fx.editLine}", "startColumn": 1, "endLine": "${fx.editLine}", "endColumn": 1, "text": "            hot = 2;\n"}` | inserted after `hot = 1;`, so it takes effect |
| 6 | `debug_hot_reload_apply` | — | applied |
| 7 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | the case's point removed |
| 8 | `debug_continue` | — | running |
| 9 | fixture action | — | wait for the `end` record in ${fx.consoleOracle}; every `visit` record after the first has hot = 2 |

**Expected result**: Program shows the new behavior without restart.

**Independent oracle**: QaConsole oracle: hot = 2 after the apply.

**Cleanup**: Undo the inserted line; remove the case group. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed. Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-011 — Tokens are not reused after resume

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
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the next debugLine hit (i = 1) with a new stopId; save it as ${newStopId} — capture: newStopId |
| 7 | `debug_expand` | `{"expression": "items", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}", "allowFunctionEvaluation": true}` | rejected: the setup's stopId is stale; no children returned |
| 8 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | rejected: stale stopId |
| 9 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${newStopId}"}` | 1: the current stop's token works |
| 10 | `debug_stop` | — | design mode |

**Expected result**: Expansion handles and tokens from an old stop fail; the current stop's work.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-012 — VB expression syntax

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
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped — capture: stopId, generation |
| 7 | `debug_eval_many` | `{"expressions": ["items.Count", "If(items.Count > 0, \"some\", \"none\")", "TypeOf items Is Object"], "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | VB syntax values: the count, "some" or "none", True |
| 8 | `debug_evaluate` | `{"expression": "items.Count == 1", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | a VB syntax error (== is not VB), not a crash |
| 9 | `debug_stop` | — | design mode |

**Expected result**: Expressions use VB syntax in a VB frame.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-013 — wait-for-break timeout while running

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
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
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 2}` | after about 2 s: a timeout, not a stop; the debugger state is preserved (running) and inspection is reported unavailable |
| 7 | `debug_status` | — | running; generation unchanged |
| 8 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 9 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: A wait with no reachable stop times out without changing execution.

**Independent oracle**: QaTp oracle: no visits while waiting.

**Cleanup**: Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S12-C001 — Debugger: frames, threads, break reasons, modules, and symbols

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/FrameContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/FrameContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Module wait timed out or did not recognize the modules section.
- Wait fetched symbol-search diagnostics without opting in.
- Call stack limit or hasMore is incorrect.
- Selected caller context is incorrect.
- A tool changed the selected frame or thread.
- Scoped locals came from the wrong frame.
- Scoped evaluation failed.
- Scoped assignment did not update the leaf local.
- Failed inspection changed selection.
- Step did not expose stepCompleted.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C002 — Debugger: compact composites preserve pause and source evidence

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/SnapshotContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/SnapshotContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Snapshot changed the guarded pause.
- Snapshot lost source or local evidence.
- Snapshot repeated identical pause state.
- Compact batch lost the guarded expression values.
- Snapshot ignored the requested frame.
- Compact batch ignored the requested frame.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C003 — Debugger: stack locals evaluations and watches share exact caller identity

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/FrameContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/FrameContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Managed caller source position was not exposed.
- Evaluation context did not identify the guarded caller.
- Guarded inspection mixed values from different frames.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C004 — Debugger: stack and watch guards reject stale tokens without adding artifacts

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/FrameContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/FrameContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- A tool accepted a stale pause guard.
- Rejected watch addition left a saved expression.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C005 — Debugger: explicit leaf identity does not replace the selected caller

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/FrameContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/FrameContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Targeted inspection did not identify the leaf frame.
- Targeted inspection changed the selected caller.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C006 — Debugger: bounded expansion uses pause guard and child paging

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ExpansionContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ExpansionContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Expansion policy or child bound was not preserved.
- Expansion paging cursor is incorrect.
- Expansion lost its caller/pause identity.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C007 — Debugger: selected frame metadata identifies the caller

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/FrameContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/FrameContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Selected frame metadata is incorrect.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C008 — Debugger: recursive frame selection is unique and snapshots preserve it

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/FrameContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/FrameContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Missing: three recursive frames.
- Snapshot selected the wrong recursive frame.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C009 — Debugger: module_list reports loaded symbols and process identity

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ModuleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ModuleContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Module PID does not match the debugged process.
- Standalone module identity differs from the breakpoint snapshot.
- Opt-in symbol-search diagnostics are missing.
- Module listing changed the selected thread or frame.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C010 — Debugger: an assembly without a PDB reports no loaded symbols

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ModuleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ModuleContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Controlled missing-symbol module could not be enumerated.
- No-symbols fixture was not loaded.
- Assembly without a PDB incorrectly reports loaded symbols.
- Assembly without symbols reported a symbol file.
- Missing-symbol inspection changed selection.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C011 — Debugger: $tool returns filtered modules and symbol diagnostics

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ModuleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ModuleContractTests.cs) |
| Required variants | 2 |

**The test fails for any of these reasons**

- Snapshot returned a different module instance.
- Snapshot omitted requested symbol diagnostics.
- Modules displaced call-stack inspection or were unrecognized.
- Module snapshot changed the selected frame.

**Expected result**: None of these happens in any variant. All 2 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C012 — Debugger: $tool leaves modules opt-in

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ModuleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ModuleContractTests.cs) |
| Required variants | 2 |

**The test fails for any of these reasons**

- Snapshot fetched modules without including them.
- Default snapshot changed selection.

**Expected result**: None of these happens in any variant. All 2 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C013 — Debugger: $tool distinguishes an unmatched module from missing symbols

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ModuleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ModuleContractTests.cs) |
| Required variants | 3 |

**The test fails for any of these reasons**

- Unmatched module should return an empty supported result.

**Expected result**: None of these happens in any variant. All 3 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C014 — Debugger: $tool rejects an invalid module PID

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ModuleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ModuleContractTests.cs) |
| Required variants | 3 |

**The test fails for any of these reasons**

- Invalid module PID was not rejected before dispatch.
- Invalid module query changed selection.

**Expected result**: None of these happens in any variant. All 3 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C015 — Debugger: $tool rejects a process outside the session

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ModuleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ModuleContractTests.cs) |
| Required variants | 3 |

**The test fails for any of these reasons**

- Unavailable-process query changed selection.

**Expected result**: None of these happens in any variant. All 3 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C016 — Debugger: framework top frame returns an invalid evaluation without an RPC fault

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/EvaluationContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/EvaluationContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Blocked worker thread was not found.
- Blocked worker did not pause in framework code.
- Unavailable expression was not returned as an informative invalid value.
- Framework-frame inspection changed selection.
- Unavailable batch evaluations were not preserved as invalid entries.
- Unavailable snapshot watch was not returned as invalid.
- Managed caller frame was not found below the framework frame.
- Explicit managed caller evaluation failed.
- Managed caller inspection changed selection.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C017 — Debugger: thread evaluation with explicitFrame=$explicitFrame

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ThreadContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ThreadContractTests.cs) |
| Required variants | 2 |

**The test fails for any of these reasons**

- Inspection did not evaluate in the requested thread.
- Thread inspection changed the original selection.

**Expected result**: None of these happens in any variant. All 2 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C018 — Debugger: thread-scoped $tool preserves selection

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/ThreadContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ThreadContractTests.cs) |
| Required variants | 8 |

**The test fails for any of these reasons**

- A tool did not work in the requested thread.
- Thread targeting changed the module query scope.
- Another thread incorrectly marked a frame current at the same depth.
- A tool changed the original selection.

**Expected result**: None of these happens in any variant. All 8 variant(s) pass, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C019 — Debugger: running snapshots and wait timeouts omit modules

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/SnapshotContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/SnapshotContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Running wait should time out without collecting modules.
- Snapshot queried modules while the debuggee was running.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C020 — Debugger: manual pause returns modules in the wait result

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/SnapshotContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/SnapshotContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Manual pause did not settle in break mode.
- Resuming and pausing changed the loaded module instance.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-C021 — Debugger: ended sessions omit snapshot modules and reject module_list

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S12_Inspection/SnapshotContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/SnapshotContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Ended session returned module inspection data.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S12-014 — Hot Reload changes a method that has run before

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `breakpoint_set`, `debug_continue`, `debug_evaluate`, `debug_hot_reload_apply`, `debug_start`, `debug_wait_for_break`, `editor_replace`, `startup_project_set` |
| Execution | auto |
| C# test | [S12_Inspection/HotReloadMethodTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/HotReloadMethodTests.cs) |

**Procedure**

1. Stop in a loop after a method has run twice.
2. Change the method and apply Hot Reload.
3. Continue once.

**Expected result**: The counter is 2 before and 8 after: the third call used the new code.

### S12-015 — Expansion pages cut by their time budget skip no element

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `breakpoint_set`, `debug_expand`, `debug_start`, `debug_wait_for_break`, `startup_project_set` |
| Execution | auto |
| C# test | [S12_Inspection/ExpansionPagingTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/ExpansionPagingTests.cs) |

**Procedure**

1. Stop where a list of 10,000 elements is in scope.
2. Read 20 pages with `budgetMilliseconds: 100`, each from the `nextOffset` of the one before.

**Expected result**: The pages together have every element once and in order, although their time ran out.

### S12-016 — Hot Reload reports a change that Visual Studio rejects

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `breakpoint_set`, `debug_hot_reload_apply`, `debug_start`, `debug_wait_for_break`, `dialog_list`, `editor_replace`, `startup_project_set` |
| Execution | auto |
| C# test | [S12_Inspection/HotReloadRejectionTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/HotReloadRejectionTests.cs) |

**Procedure**

1. Stop in the program and give one of its classes another base class.
2. Apply Hot Reload.

**Expected result**: The apply fails with `dialog_blocked` and names the dialog that Visual Studio opened; `dialog_list` lists the same dialog.

### S12-C022 — Expansion: the reply has the tree of members, its next offset and context

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `debug_expand` |
| Execution | auto |
| C# test | [S12_Inspection/DocumentedReplyTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/DocumentedReplyTests.cs) |

**Procedure**

1. Expand a list of three in a paused program: completely, with `maxChildren: 1` and with its context.

**Expected result**: The members are in the tree under `expansion.root`. A part has a `nextOffset` and the reason `childLimit`, and the requested context comes as `context`.

### S12-C023 — Stops: a location has the column of the statement

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `debug_step`, `debug_wait_for_break` |
| Execution | auto |
| C# test | [S12_Inspection/DocumentedReplyTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/DocumentedReplyTests.cs) |

**Procedure**

1. Pause at a breakpoint, then step once.

**Expected result**: Both locations have the column at which the statement starts.

### S12-C024 — Snapshot: an action is carried out once, before the inspection

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `build_solution`, `debug_snapshot`, `debug_start`, `debug_status`, `debug_wait_for_break`, `document_write` |
| Execution | auto |
| C# test | [S12_Inspection/SnapshotActionContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/SnapshotActionContractTests.cs) |

**Procedure**

1. Pause at a breakpoint. Call `debug_snapshot` with `stepOver`, `stepInto`, `stepOut` and `stepOver` again, each with the identity of the pause before it.
2. Call it with `stepOver` and the identity of the first pause.
3. Call it with `continue` up to the next breakpoint, then with `continue` and a short wait while the program runs on, then with `break`.

**Expected result**: Every action runs exactly once, and the call stack and locals are those of the new stop. The call for an earlier pause is refused and moves nothing. The end of the wait is reported as `timedOut` and leaves the program running; `break` pauses it.

### S12-C025 — Hot Reload applies a change that another program saved

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `breakpoint_set`, `debug_continue`, `debug_evaluate`, `debug_hot_reload_apply`, `debug_start`, `debug_wait_for_break`, `startup_project_set` |
| Execution | auto |
| C# test | [S12_Inspection/HotReloadMethodTests.cs](../E2E/NetVsMcp.E2E.Tests/S12_Inspection/HotReloadMethodTests.cs) |

**Procedure**

1. Stop in a loop after a method has run twice.
2. Change the method in its file from outside Visual Studio, and apply Hot Reload at once.
3. Continue once.

**Expected result**: The change is applied. The counter is 2 before and 8 after: the third call used the new code.
