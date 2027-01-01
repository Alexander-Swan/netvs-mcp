# S14 Tracepoints — functional cases

Creation, formatting, side effects and VS hand-off, retention, files, dumps, lifecycle.

51 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S14-A01](#s14-a01--routing-to-the-explicit-session) | Routing to the explicit session | P0 | negative | FX-MULTI |
| [S14-A02](#s14-a02--set-before-start-while-running-while-paused) | Set before start, while running, while paused | P0 | positive | FX-TP |
| [S14-A03](#s14-a03--path-forms-and-duplicate-basenames) | Path forms and duplicate basenames | P1 | positive | FX-PATHS |
| [S14-A04](#s14-a04--invalid-message-line-and-path) | Invalid message, line and path | P1 | negative | FX-TP |
| [S14-A05](#s14-a05--group-trim-and-case-rules) | Group trim and case rules | P1 | positive | FX-TP |
| [S14-A06](#s14-a06--repeated-creation-and-duplicate-names) | Repeated creation and duplicate names | P1 | state | FX-TP |
| [S14-B01](#s14-b01--literals-and-expression-combinations) | Literals and expression combinations | P0 | positive | FX-TP |
| [S14-B02](#s14-b02--braces-escapes-and-malformed-templates) | Braces, escapes and malformed templates | P1 | positive | FX-TP |
| [S14-B03](#s14-b03--keywords-function-tid-pid-tname-caller) | Keywords $FUNCTION $TID $PID $TNAME $CALLER | P1 | positive | FX-TP |
| [S14-B04](#s14-b04--primitive-collection-and-object-values) | Primitive, collection and object values | P0 | positive | FX-TP |
| [S14-B05](#s14-b05--tostring-debuggerdisplay-datetime-datetimeoffset) | ToString, DebuggerDisplay, DateTime, DateTimeOffset | P0 | positive | FX-TP |
| [S14-B06](#s14-b06--evaluation-errors) | Evaluation errors | P1 | negative | FX-TP |
| [S14-B08](#s14-b08--non-english-diagnostics-and-regional-formats) | Non-English diagnostics and regional formats | P1 | positive | FX-LOCALE |
| [S14-C01](#s14-c01--increments-and-assignments-run-once) | Increments and assignments run once | P0 | positive | FX-TP |
| [S14-C02](#s14-c02--side-effect-on-a-type-name-only-value) | Side effect on a type-name-only value | P0 | positive | FX-TP |
| [S14-C03](#s14-c03--side-effect-beforeafter-a-real-call-value) | Side effect before/after a real-call value | P0 | positive | FX-TP |
| [S14-C04](#s14-c04--mutating-or-throwing-tostring) | Mutating or throwing ToString | P0 | positive | FX-TP |
| [S14-C05](#s14-c05--hand-off-persistence-and-message-edits) | Hand-off persistence and message edits | P1 | state | FX-TP |
| [S14-C06](#s14-c06--thread-attribution-of-hand-off-messages) | Thread attribution of hand-off messages | P0 | positive | FX-TP |
| [S14-C07](#s14-c07--unrelated-debug-output-while-a-hit-is-pending) | Unrelated debug output while a hit is pending | P1 | positive | FX-TP |
| [S14-C08](#s14-c08--exit-before-the-hand-off-message-arrives) | Exit before the hand-off message arrives | P1 | state | FX-TP |
| [S14-C09](#s14-c09--large-mixed-batch-attribution) | Large mixed batch attribution | P1 | positive | FX-TP |
| [S14-C10](#s14-c10--r01-calls-refused-by-the-check-are-recorded-from-the-first-hit) | R01: calls refused by the check are recorded from the first hit | P0 | positive | FX-TP |
| [S14-C11](#s14-c11--r02-type-changes-between-hits) | R02: type changes between hits | P0 | positive | FX-TP |
| [S14-D01](#s14-d01--enabledisable-and-conditions) | Enable/disable and conditions | P1 | positive | FX-TP |
| [S14-D02](#s14-d02--hit-count-modes) | Hit-count modes | P1 | positive | FX-TP |
| [S14-D03](#s14-d03--group-operations) | Group operations | P1 | positive | FX-TP |
| [S14-D04](#s14-d04--colocated-stopping-and-continuing-points) | Colocated stopping and continuing points | P1 | state | FX-TP |
| [S14-D05](#s14-d05--native-dependencies) | Native dependencies | P2 | positive | FX-TP |
| [S14-D06](#s14-d06--legacy-action-breakpoints) | Legacy action breakpoints | P2 | positive | FX-TP |
| [S14-E05](#s14-e05--clear-by-scope) | Clear by scope | P0 | positive | FX-TP |
| [S14-G01](#s14-g01--removal-selectors) | Removal selectors | P0 | positive | FX-TP |
| [S14-G07](#s14-g07--r03-case-insensitive-group-dump) | R03: case-insensitive group dump | P0 | positive | FX-TP |
| [S14-H01](#s14-h01--collection-status-lifecycle) | Collection status lifecycle | P0 | state | FX-TP |
| [S14-H02](#s14-h02--ten-restarts) | Ten restarts | P1 | state | FX-TP |
| [S14-H03](#s14-h03--two-sessions-with-identical-names) | Two sessions with identical names | P1 | state | FX-MULTI |
| [S14-H04](#s14-h04--disconnect-and-uncertain-retries) | Disconnect and uncertain retries | P2 | state | FX-TP |
| [S14-H05](#s14-h05--solution-and-vs-reopen) | Solution and VS reopen | P2 | state | FX-TP |
| [S14-H06](#s14-h06--attached-process-detachterminate) | Attached process detach/terminate | P1 | state | FX-TP |
| [S14-V01](#s14-v01--vb-values-and-method-calls) | VB values and method calls | P0 | positive | FX-VB |
| [S14-V02](#s14-v02--vb-side-effect-through-a-function-call-runs-once) | VB side effect through a function call runs once | P0 | positive | FX-VB |
| [S14-V03](#s14-v03--vb-datetimeoffset-hand-off) | VB DateTimeOffset hand-off | P0 | positive | FX-VB |
| [S14-V04](#s14-v04--vb-r01-side-effect-with-a-real-call) | VB R01: side effect with a real call | P0 | positive | FX-VB |
| [S14-V05](#s14-v05--vb-evaluation-errors) | VB evaluation errors | P1 | positive | FX-VB |
| [S14-C12](#s14-c12--two-handed-off-points-on-one-thread) | Two handed-off points on one thread | P0 | positive | FX-TP |
| [S14-C13](#s14-c13--tracepoint-inside-a-called-method) | Tracepoint inside a called method | P0 | positive | FX-TP |
| [S14-C14](#s14-c14--tracepoints-while-debug-output-is-flooded) | Tracepoints while debug output is flooded | P1 | positive | FX-TP |
| [S14-C15](#s14-c15--unloading-an-application-domain-loses-no-pending-message) | Unloading an application domain loses no pending message | P1 | positive | FX-CONTRACTS |
| [S14-I04](#s14-i04--every-hit-is-recorded-once-on-one-and-four-threads) | Every hit is recorded once, on one and four threads | P1 | positive | FX-TP |
| [S14-I05](#s14-i05--reads-and-dumps-miss-nothing-during-hits) | Reads and dumps miss nothing during hits | P1 | positive | FX-TP |
| [S14-C16](#s14-c16--reply-paths-belong-to-the-session-the-call-names) | Reply paths belong to the session the call names | P1 | positive | FX-MULTI |
| [S14-E09](#s14-e09--clear-by-name-line-and-file) | Clear by name, line and file | P0 | positive | FX-CONTRACTS |

### S14-A01 — Routing to the explicit session

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#A01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "x", "groupName": "${case.group}", "session": "${fx.second.solutionPath}"}` | created in the second session only |
| 2 | `breakpoint_list` | `{"solutionPath": "${fx.second.solutionPath}"}` | the point is listed |
| 3 | `breakpoint_list` | `{"solutionPath": "${fx.solutionPath}"}` | no such point in the first session (same solution name) |
| 4 | `startup_project_set` | `{"projectName": "${fx.consoleProject}", "solutionPath": "${fx.second.solutionPath}"}` | startup project set |
| 5 | `debug_start` | `{"solutionPath": "${fx.second.solutionPath}"}` | running |
| 6 | fixture action | — | wait until ${fx.consoleOracle} of the second copy has its `end` record |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "session": "${fx.second.solutionPath}", "maxRecords": 500}` | 20 records |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "session": "${fx.solutionPath}"}` | no records in the first session |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section A row A01.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}, solutionPath=${fx.second.solutionPath}) then breakpoint_list(solutionPath=${fx.second.solutionPath}) shows none of its points [${fx.second.solutionPath}]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}, session=${fx.second.solutionPath}) then tracepoint_data(groupName=${case.group}, session=${fx.second.solutionPath}) returns 0 records [${fx.second.solutionPath}]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in ${fx.second.solutionPath}. Debug state, for each of ${fx.second.solutionPath}: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-A02 — Set before start, while running, while paused

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#A02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "i={i}", "groupName": "${case.group}"}` | point created |
| 2 | `breakpoint_list` | — | continuing source point |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records from the point set before start — capture: nextSequence |
| 9 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "j={i}", "groupName": "${case.group}"}` | point created |
| 10 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 11 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 30 records: the first batch's 10 i= records, then 10 i= and 10 j= from the second batch (history is cumulative) |
| 12 | `debug_break` | — | paused — capture: stopId |
| 13 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpExitLine}", "message": "e={count}", "groupName": "${case.group}"}` | point created |
| 14 | `debug_continue` | — | running |
| 15 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 16 | `debug_status` | — | design mode: the debug session ended with the program |
| 17 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 31 records: the 30 above plus one e= record from the point set while paused |
| 18 | fixture action | — | compare with the oracle: the i= and j= records carry exactly the visit tokens' i values of their batches; no user-visible stop happened except debug_break |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section A row A02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-A03 — Path forms and duplicate basenames

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-PATHS |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#A03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.unicodeFile}", "line": "${fx.tpLine}", "message": "u={i}", "groupName": "${case.group}"}` | binds the exact file |
| 2 | `startup_project_set` | `{"projectName": "${fx.pathsProject}"}` | startup project set |
| 3 | `debug_start` | — | running |
| 4 | fixture action | — | wait for ProjectA to exit (20 lines on its console, about 4 s) |
| 5 | `tracepoint_data` | `{"documentPath": "${fx.unicodeFile}", "maxRecords": 500}` | 20 records u=0..u=19 whose file is the unicode file — capture: nextSequence |
| 6 | `tracepoint_data` | `{"documentPath": "${fx.sharedB}"}` | no records for the other project's file |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section A row A03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-A04 — Invalid message, line and path

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#A04 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "", "groupName": "${case.group}"}` | rejected |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": 0, "message": "x", "groupName": "${case.group}"}` | rejected |
| 3 | `tracepoint_set` | `{"documentPath": "", "line": "${fx.tpLine}", "message": "x", "groupName": "${case.group}"}` | rejected |
| 4 | `breakpoint_group_list` | `{"groupName": "${case.group}"}` | no point was created |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section A row A04.

**Independent oracle**: Independent breakpoint snapshots before/after rejection, removal or the deliberately uncertain request; no debuggee is run.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}.

### S14-A05 — Group trim and case rules

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#A05 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": " MiXeD-${case.group} "}` | group stored as documented |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "mixed-${case.group}", "maxRecords": 500}` | 10 records (trimmed, case-insensitive) |
| 8 | `tracepoint_data` | `{"groupName": "MIXED-${case.group}", "maxRecords": 500}` | the same 10 records |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | no records: the suffixed group is a different group |
| 10 | fixture action | — | compare with the oracle: one record per visit token, i = 0..9 |
| 11 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 12 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section A row A05.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName= MiXeD-${case.group} ) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName= MiXeD-${case.group} ) then tracepoint_data(groupName= MiXeD-${case.group} ) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-A06 — Repeated creation and duplicate names

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#A06 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "x", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "x", "groupName": "${case.group}"}` | the documented overlap outcome: the existing point is reused (its name returned) or the location is reported as ambiguous/overlapping; never a second silent point |
| 3 | `breakpoint_list` | — | at most one continuing point at the location, matching the outcome above |
| 4 | `tracepoint_remove` | `{"groupName": "${case.group}"}` | the overlap removed: no point left at the location |
| 5 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | one point at the location |
| 6 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 7 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 8 | `debug_start` | — | outcome running — capture: generation |
| 9 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 10 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 11 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 12 | fixture action | — | compare with the oracle: one record per visit token; no token recorded twice |
| 13 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 14 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section A row A06.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-B01 — Literals and expression combinations

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#B01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "lit {i}{i} [{token}] end", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: record k is `lit {i}{i} ["{token}"] end` for the k-th visit token (i twice, token quoted) |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section B row B01.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-B02 — Braces, escapes and malformed templates

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#B02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{{literal}} {\"{\"} {i", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: each message equals what a native VS tracepoint with the same text writes to the Output window for that visit |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section B row B02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-B03 — Keywords $FUNCTION $TID $PID $TNAME $CALLER

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#B03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "$FUNCTION $TID $PID $TNAME $CALLER", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: $PID equals ${processId}; $TID equals the visit record's osTid; $FUNCTION names QaTp.Program.Visit; $CALLER names Batch |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section B row B03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-B04 — Primitive, collection and object values

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#B04 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{byteMax} {dbl} {flag} {ch} {en} {nul} {arr[1]} {list.Count} {obj.Prop}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: for visit i: 255, i+0.5, i%2==0, 'Ж', (Color)(i%3), null, i+1, 2, "prop-value" |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section B row B04.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-B05 — ToString, DebuggerDisplay, DateTime, DateTimeOffset

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#B05 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{plain} {custom} {display} {when} {whenOff}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: Custom<8>, Disp X=9, and the full when/whenOff values (2026-12-31 23:59:58, offset +03:00) on every record, including the first |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section B row B05.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-B06 — Evaluation errors

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#B06 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{missing} {nullRef.Length} {throwing}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records with inline errors and evaluationError — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: every visit has a record; the program's counters did not change |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section B row B06.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-B08 — Non-English diagnostics and regional formats

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#B08 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{dbl} {when} {missing}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: dbl and when are formatted as a native tracepoint formats them under this /LCID; the {missing} error text is in the VS language |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section B row B08.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C01 — Increments and assignments run once

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#C01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{count++} {++count} {total += 2}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: batch-end minus batch-begin: count +20 and total +20 for 10 visits; record values are consecutive (0 2 2, 2 4 4, ...) |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C01.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C02 — Side effect on a type-name-only value

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Review gate | side-effects |
| Related | ../specifications/tracepoint-matrix.md#C02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{plains[idx++]}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, each showing the type name {QaTp.Plain} — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: idx +10 for the batch: the side effect ran once per hit even though the value took the type-name display path (plains holds Plain objects: no ToString override and no DebuggerDisplay) |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C03 — Side effect before/after a real-call value

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#C03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{count++} {whenOff}", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "{whenOff} {count++}", "groupName": "${case.group}"}` | point created |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 20 records: 10 from each line — capture: nextSequence |
| 9 | fixture action | — | compare with the oracle: count +20 for the batch; for each visit the tpLine record has count k and the tpLine2 record k+1; whenOff is complete on every record of both lines, including the first |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C04 — Mutating or throwing ToString

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#C04 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{mut}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: mutCalls +10 for the batch (once per hit, never twice) |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C04.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C05 — Hand-off persistence and message edits

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#C05 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{whenOff}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 5 full whenOff values — capture: nextSequence |
| 8 | `tracepoint_remove` | `{"groupName": "${case.group}"}` | removed |
| 9 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 10 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 11 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records: 5 more, i=0..4, collected without hand-off |
| 12 | fixture action | — | compare with the oracle: one record per visit token of both batches |
| 13 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 14 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C05.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C06 — Thread attribution of hand-off messages

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Review gate | thread-attribution |
| Related | ../specifications/tracepoint-matrix.md#C06 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpThreadLine}", "message": "{whenOff} {token}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `threads 4 25` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 100 records — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: build token -> osTid from the thread-visit records (and thread name -> osTid from thread-start); every record's threadId equals the osTid of its own token's thread; each of the 100 tokens appears exactly once |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C06.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C07 — Unrelated debug output while a hit is pending

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#C07 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{whenOff} {token}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append `noise on` to ${fx.gate} |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 9 | fixture action | — | compare with the oracle: no record contains `qa-noise`; each record's token is its own visit's token |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C07.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C08 — Exit before the hand-off message arrives

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#C08 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpExitLine}", "message": "{whenOff}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 1` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 8 | `debug_status` | — | design mode: the debug session ended with the program |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 1 record with the full value or an evaluationError; never missing — capture: nextSequence |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C08.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C09 — Large mixed batch attribution

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#C09 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{token} {whenOff}", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "{token} {i}", "groupName": "${case.group}"}` | point created |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 200` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 400 records (read every page with afterSequence) — capture: nextSequence |
| 9 | fixture action | — | compare with the oracle: each of the 200 visit tokens appears exactly once per line; i matches the token |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C09.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C10 — R01: calls refused by the check are recorded from the first hit

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Review gate | R01 |
| Related | ../specifications/tracepoint-matrix.md#C10 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "s={whenOff.ToString()}", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "{count++} {whenOff.ToString()}", "groupName": "${case.group}"}` | point created |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 20 records — capture: nextSequence |
| 9 | fixture action | — | compare with the oracle: the first record of each line already has the real string; count +10 for the batch |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C10.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C11 — R02: type changes between hits

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Review gate | R02 |
| Related | ../specifications/tracepoint-matrix.md#C11 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "value={value}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: by i%5: null, i, the full DateTimeOffset, Custom<8>, "text<i>"; every DateTimeOffset hit is complete |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section C row C11.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-D01 — Enable/disable and conditions

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#D01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}", "condition": "i % 2 == 0"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 5 records — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: exactly i = 0, 2, 4, 6, 8 |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section D row D01.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-D02 — Hit-count modes

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#D02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}", "hitCount": 3, "hitCountType": "multiple"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 3 records — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: exactly i = 2, 5, 8 (hits 3, 6, 9) |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section D row D02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-D03 — Group operations

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#D03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 3 | `breakpoint_group_enable` | `{"groupName": "${case.group}", "enabled": false}` | 2 disabled |
| 4 | `breakpoint_group_list` | `{"groupName": "${case.group}"}` | 2 points, disabled |
| 5 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 6 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 7 | `debug_start` | — | outcome running — capture: generation |
| 8 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 9 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 10 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | no records while disabled — capture: nextSequence |
| 11 | `breakpoint_group_enable` | `{"groupName": "${case.group}", "enabled": true}` | 2 enabled |
| 12 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 13 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, from the second batch only |
| 14 | fixture action | — | compare with the oracle: the records' tokens are the second batch's |
| 15 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 16 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section D row D03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-D04 — Colocated stopping and continuing points

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#D04 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "groupName": "${case.group}"}` | stopping breakpoint created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "x", "groupName": "${case.group}"}` | the documented overlap outcome for a stopping and a continuing point at one location (reported as overlapping/ambiguous, or collectionError); no silent second point |
| 3 | `breakpoint_list` | — | the location's points exactly as the outcome above says |
| 4 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | the case's overlapping points removed: none left at the location |
| 5 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | one continuing point at the location |
| 6 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 7 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 8 | `debug_start` | — | outcome running — capture: generation |
| 9 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 10 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 11 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 12 | `debug_status` | — | running: no stop at the location |
| 13 | fixture action | — | compare with the oracle: one record per visit token |
| 14 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 15 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section D row D04.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-D05 — Native dependencies

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#D05 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "condition": "i == 2", "groupName": "${case.group}"}` | the stopping prerequisite on tpLine2; save its name as ${prereq} — capture: prereq, prereq=$ |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "actionMessage": "dep {i}", "continueAfterAction": true, "dependsOnBreakpointName": "${prereq}", "groupName": "${case.group}"}` | a continuing (collecting) dependent on tpLine, bound |
| 3 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpExitLine}", "message": "x", "groupName": "${case.group}"}` | a continuing tracepoint; save its name as ${tpName} — capture: tpName, tpName=$ |
| 4 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpThreadLine}", "dependsOnBreakpointName": "${tpName}", "groupName": "${case.group}"}` | rejected: a non-stopping tracepoint cannot be a prerequisite; nothing created at tpThreadLine |
| 5 | `tracepoint_remove` | `{"name": "${tpName}"}` | removed before launch, so its exit hit cannot add records to the group |
| 6 | `breakpoint_list` | — | the dependent: dependsOnBreakpointName ${prereq}, dependencyEnforced true |
| 7 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 8 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 9 | `debug_start` | — | outcome running — capture: generation |
| 10 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 11 | fixture action | — | append the line `run 5` to ${fx.gate} |
| 12 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at the prerequisite (tpLine2, i = 2) — capture: stopId, generation |
| 13 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 0 records: the dependent collected nothing for i = 0..2 (unmet: tpLine runs before tpLine2 in each visit) — capture: nextSequence |
| 14 | `debug_continue` | — | running |
| 15 | fixture action | — | wait for the batch's `batch-end` record in ${fx.oracleGlob} |
| 16 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | exactly 2 records, `dep 3` and `dep 4`: collection started after the prerequisite was hit (met) |
| 17 | fixture action | — | compare with the oracle: the 2 records' tokens are the batch's visits i = 3 and 4 |
| 18 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 19 | `debug_status` | — | design mode: the debug session ended with the program |
| 20 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 21 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 22 | `debug_start` | — | outcome running — capture: generation |
| 23 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 24 | fixture action | — | append the line `run 5` to ${fx.gate} |
| 25 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at the prerequisite again (i = 2) in the new debug session — capture: stopId, generation |
| 26 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | still exactly the 2 earlier records: in the new session the dependent was unmet again for i = 0..2 (reset) |
| 27 | `debug_continue` | — | running |
| 28 | fixture action | — | wait for the batch's `batch-end` record |
| 29 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 4 records: the earlier 2, then `dep 3` and `dep 4` of this session |
| 30 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 31 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section D row D05.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-D06 — Legacy action breakpoints

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#D06 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 0 records: nothing retained from an earlier run of this case (cleanup clears the group) |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "groupName": "${case.group}", "action": "log", "actionMessage": "{i}", "continueAfterAction": true}` | collected like a tracepoint |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 9 | `debug_status` | — | running; no stop |
| 10 | fixture action | — | compare with the oracle: i = 0..9 |
| 11 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 12 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section D row D06.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-E05 — Clear by scope

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#E05 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "{i}", "groupName": "${case.group}-other"}` | — |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data_clear` | `{"groupName": "${case.group}"}` | removed 5 |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}-other"}` | 5 records remain |
| 10 | `tracepoint_data_clear` | — | rejected: needs a scope |
| 11 | `tracepoint_data_clear` | `{"all": true}` | everything cleared in this owned session |
| 12 | `tracepoint_data` | `{"groupName": "${case.group}-other"}` | no records |
| 13 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 14 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section E row E05.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=${case.group}-other) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]; tracepoint_data_clear(groupName=${case.group}-other) then tracepoint_data(groupName=${case.group}-other) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-G01 — Removal selectors

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#G01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "a", "groupName": "${case.group}"}` |  — capture: tpName, tpName=$ |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "b", "groupName": "${case.group}"}` | point created |
| 3 | `tracepoint_remove` | `{"name": "${tpName}"}` | only the first removed |
| 4 | `breakpoint_group_list` | `{"groupName": "${case.group}"}` | 1 point left |
| 5 | `tracepoint_remove` | `{"groupName": "${case.group}"}` | the rest removed |
| 6 | `tracepoint_remove` | — | rejected: needs name or groupName |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section G row G01.

**Independent oracle**: Independent breakpoint snapshots before/after rejection, removal or the deliberately uncertain request; no debuggee is run.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}.

### S14-G07 — R03: case-insensitive group dump

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Review gate | R03 |
| Related | ../specifications/tracepoint-matrix.md#G07 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "p{i}", "groupName": "${case.group}-Pricing"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "o{i}", "groupName": "${case.group}-other"}` | point created |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_remove` | `{"groupName": "${case.group}-Pricing"}` | the Pricing point removed; its 5 records stay retained |
| 9 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "P{i}", "groupName": "${case.group}-PRICING"}` | the same location recreated in group spelled PRICING (same generated name) |
| 10 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 11 | `tracepoint_data` | `{"groupName": "${case.group}-pRiCiNg", "maxRecords": 500}` | 10 records: p0..p4 then P0..P4 |
| 12 | `tracepoint_remove` | `{"groupName": "${case.group}-PRICING", "filePath": "${run.root}/g07.jsonl"}` | dumpedRecords 10 with the live point's exact spelling (the defect dumped 5) |
| 13 | `tracepoint_data` | `{"groupName": "${case.group}-other", "maxRecords": 500}` | the other group's 10 records (o0..o4 twice) remain |
| 14 | fixture action | — | compare: g07.jsonl has 10 lines, p0..p4 (groupName as first spelled) then P0..P4, and no o records; the i values match the visits of the oracle's two batches |
| 15 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 16 | `debug_status` | — | design mode: the debug session ended with the program |
| 17 | `tracepoint_remove` | `{"groupName": "${case.group}-other"}` | removed |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section G row G07.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}-Pricing) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=${case.group}-other) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=${case.group}-PRICING) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}-Pricing) then tracepoint_data(groupName=${case.group}-Pricing) returns 0 records [the fixture's session]; tracepoint_data_clear(groupName=${case.group}-other) then tracepoint_data(groupName=${case.group}-other) returns 0 records [the fixture's session]; tracepoint_data_clear(groupName=${case.group}-PRICING) then tracepoint_data(groupName=${case.group}-PRICING) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-H01 — Collection status lifecycle

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#H01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | collectionStatus waitingForDebugger — capture: nextSequence |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | collecting; 10 records, one per visit token of the batch, in visit order |
| 9 | `debug_stop` | — | — |
| 10 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | waitingForDebugger again; 10 records kept |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section H row H01.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-H02 — Ten restarts

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#H02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | fixture action | — | ten times: debug_restart (each returns restarted with a higher generation), wait for the new PID's `ready` record, then `run 5` and wait for its batch-end |
| 8 | `debug_status` | — | running; generation is 10 above the first launch's |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 55 records (read every page); sequences strictly increase across generations — capture: nextSequence |
| 10 | fixture action | — | compare with the oracle files of all 11 PIDs: one record per visit |
| 11 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 12 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section H row H02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-H03 — Two sessions with identical names

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#H03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "a{i}", "groupName": "${case.group}", "session": "${fx.solutionPath}"}` | — |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "b{i}", "groupName": "${case.group}", "session": "${fx.second.solutionPath}"}` | — |
| 3 | `startup_project_set` | `{"projectName": "${fx.consoleProject}", "solutionPath": "${fx.solutionPath}"}` | startup project set |
| 4 | `debug_start` | `{"solutionPath": "${fx.solutionPath}"}` | — |
| 5 | `startup_project_set` | `{"projectName": "${fx.consoleProject}", "solutionPath": "${fx.second.solutionPath}"}` | startup project set |
| 6 | `debug_start` | `{"solutionPath": "${fx.second.solutionPath}"}` | — |
| 7 | fixture action | — | wait until both copies' oracle files have their `end` record |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "session": "${fx.solutionPath}", "maxRecords": 500}` | 20 a-records only |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}", "session": "${fx.second.solutionPath}", "maxRecords": 500}` | 20 b-records only |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section H row H03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}, solutionPath=${fx.solutionPath}) then breakpoint_list(solutionPath=${fx.solutionPath}) shows none of its points [${fx.solutionPath}]; breakpoint_group_remove(groupName=${case.group}, solutionPath=${fx.second.solutionPath}) then breakpoint_list(solutionPath=${fx.second.solutionPath}) shows none of its points [${fx.second.solutionPath}]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}, session=${fx.solutionPath}) then tracepoint_data(groupName=${case.group}, session=${fx.solutionPath}) returns 0 records [${fx.solutionPath}]; tracepoint_data_clear(groupName=${case.group}, session=${fx.second.solutionPath}) then tracepoint_data(groupName=${case.group}, session=${fx.second.solutionPath}) returns 0 records [${fx.second.solutionPath}]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in ${fx.solutionPath}, ${fx.second.solutionPath}. Debug state, for each of ${fx.solutionPath}, ${fx.second.solutionPath}: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-H04 — Disconnect and uncertain retries

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#H04 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | drop the MCP connection before the response arrives (procedure in the case's ref) |
| 3 | `breakpoint_list` | — | inspect before retrying tracepoint_set: exactly one point exists |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section H row H04.

**Independent oracle**: Independent breakpoint snapshots before/after rejection, removal or the deliberately uncertain request; no debuggee is run.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}.

### S14-H05 — Solution and VS reopen

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#H05 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `debug_stop` | — | — |
| 8 | `solution_close` | — | — |
| 9 | `solution_open` | `{"path": "${fx.solutionPath}"}` | — |
| 10 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | the 5 records are kept with their sequence numbers: retained data is cleared only by cleanup or when VS closes — capture: nextSequence |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section H row H05.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-H06 — Attached process detach/terminate

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#H06 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | start QaTp/bin/Debug/net10.0/QaTp.exe P1 outside the debugger, working folder QaTp/; wait for its `ready` record and save its PID as ${processId} |
| 3 | `debug_attach` | `{"processId": "${processId}"}` | attached |
| 4 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 5 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 5 records — capture: nextSequence |
| 6 | `process_detach` | `{"processId": "${processId}"}` | detached; process keeps running |
| 7 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | still 5 records |
| 9 | fixture action | — | append `exit` to ${fx.gate}; the process exits on its own |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section H row H06.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-V01 — VB values and method calls

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#vb |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.vbFile}", "line": "${fx.vbLoopLine}", "message": "n={name} a={items(1)} f={flag} u={name.ToUpper()} t={token}", "groupName": "${case.group}"}` | VB point created |
| 2 | fixture action | — | create ${fx.vbGate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.vbProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.vbOracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.vbGate}; wait (max 60 s) until ${fx.vbOracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: for visit i: n="vb<i>", a=i+1, f=(i Mod 2 = 0), u="VB<i>", t is the visit token |
| 9 | fixture action | — | append `exit` to ${fx.vbGate}; wait for the `exit` record in ${fx.vbOracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.

**Independent oracle**: QaVb oracle file (counters and visit tokens).

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-V02 — VB side effect through a function call runs once

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb |
| Execution | auto |
| Review gate | side-effects |
| Related | ../specifications/tracepoint-matrix.md#vb |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.vbFile}", "line": "${fx.vbLoopLine}", "message": "{Bump()}", "groupName": "${case.group}"}` | VB point created |
| 2 | fixture action | — | create ${fx.vbGate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.vbProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.vbOracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.vbGate}; wait (max 60 s) until ${fx.vbOracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: methodCalls +10 for the batch; record values are consecutive |
| 9 | fixture action | — | append `exit` to ${fx.vbGate}; wait for the `exit` record in ${fx.vbOracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.

**Independent oracle**: QaVb oracle file (counters and visit tokens).

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-V03 — VB DateTimeOffset hand-off

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#vb |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.vbFile}", "line": "${fx.vbLoopLine}", "message": "{whenOff}", "groupName": "${case.group}"}` | VB point created |
| 2 | fixture action | — | create ${fx.vbGate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.vbProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.vbOracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.vbGate}; wait (max 60 s) until ${fx.vbOracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: every record, including the first, has the full value with offset +03:00 |
| 9 | fixture action | — | append `exit` to ${fx.vbGate}; wait for the `exit` record in ${fx.vbOracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.

**Independent oracle**: QaVb oracle file (counters and visit tokens).

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-V04 — VB R01: side effect with a real call

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb |
| Execution | auto |
| Review gate | R01 |
| Related | ../specifications/tracepoint-matrix.md#vb |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.vbFile}", "line": "${fx.vbLoopLine}", "message": "{Bump()} {whenOff.ToString()}", "groupName": "${case.group}"}` | VB point created |
| 2 | fixture action | — | create ${fx.vbGate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.vbProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.vbOracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.vbGate}; wait (max 60 s) until ${fx.vbOracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: methodCalls +10; the first record already has the real string |
| 9 | fixture action | — | append `exit` to ${fx.vbGate}; wait for the `exit` record in ${fx.vbOracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.

**Independent oracle**: QaVb oracle file (counters and visit tokens).

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-V05 — VB evaluation errors

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#vb |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.vbFile}", "line": "${fx.vbLoopLine}", "message": "{missingSymbol} {name}", "groupName": "${case.group}"}` | VB point created |
| 2 | fixture action | — | create ${fx.vbGate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.vbProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.vbOracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.vbGate}; wait (max 60 s) until ${fx.vbOracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records with an inline error for missingSymbol — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: the name values are still correct for every visit |
| 9 | fixture action | — | append `exit` to ${fx.vbGate}; wait for the `exit` record in ${fx.vbOracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: The VB expression is evaluated by the VB evaluator with the C# rows' guarantees.

**Independent oracle**: QaVb oracle file (counters and visit tokens).

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-C12 — Two handed-off points on one thread

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Tools | `debug_start`, `debug_status`, `startup_project_set`, `tracepoint_data`, `tracepoint_set` |
| Execution | auto |
| C# test | [S14_Tracepoints/HandOffTests.cs](../E2E/NetVsMcp.E2E.Tests/S14_Tracepoints/HandOffTests.cs) |

**Procedure**

1. Set two tracepoints on one visit whose values Visual Studio has to evaluate.
2. Run 100 visits and read the records after the program has ended.

**Expected result**: There are 200 records, and each has the text of its own point and line.

### S14-C13 — Tracepoint inside a called method

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Tools | `debug_start`, `debug_status`, `startup_project_set`, `tracepoint_data`, `tracepoint_set` |
| Execution | auto |
| C# test | [S14_Tracepoints/HandOffTests.cs](../E2E/NetVsMcp.E2E.Tests/S14_Tracepoints/HandOffTests.cs) |

**Procedure**

1. Set a tracepoint whose message calls a method that has a tracepoint too.
2. Run 20 visits and read the records after the program has ended.

**Expected result**: Every visit is recorded, and no text is stored under the other point.

### S14-C14 — Tracepoints while debug output is flooded

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Tools | `debug_start`, `debug_status`, `output_read`, `startup_project_set`, `tracepoint_data`, `tracepoint_set` |
| Execution | auto |
| C# test | [S14_Tracepoints/FloodedOutputTests.cs](../E2E/NetVsMcp.E2E.Tests/S14_Tracepoints/FloodedOutputTests.cs) |

**Procedure**

1. Set one tracepoint that is collected directly and one that Visual Studio evaluates.
2. Run 100 visits while the program floods the debug output with similar lines.

**Expected result**: There are 200 records. Each visit appears once per point, in order, and no record has text of the flood.

### S14-C15 — Unloading an application domain loses no pending message

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `debug_start`, `solution_open`, `tracepoint_data`, `tracepoint_set` |
| Execution | auto |
| C# test | [S14_Tracepoints/AppDomainTests.cs](../E2E/NetVsMcp.E2E.Tests/S14_Tracepoints/AppDomainTests.cs) |

**Procedure**

1. Run a .NET Framework program that keeps unloading application domains during 300 tracepoint hits.

**Expected result**: All 300 messages arrive.

### S14-I04 — Every hit is recorded once, on one and four threads

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Tools | `tracepoint_data`, `tracepoint_remove`, `tracepoint_set` |
| Execution | auto |
| C# test | [S14_Tracepoints/ManyHitsTests.cs](../E2E/NetVsMcp.E2E.Tests/S14_Tracepoints/ManyHitsTests.cs) |

**Procedure**

1. Run every kind of tracepoint on one thread and on four. The long form uses 10,000 visits.

**Expected result**: Every hit that Visual Studio evaluated is recorded exactly once.

### S14-I05 — Reads and dumps miss nothing during hits

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Tools | `tracepoint_data`, `tracepoint_data_clear`, `tracepoint_remove`, `tracepoint_set` |
| Execution | auto |
| C# test | [S14_Tracepoints/ManyHitsTests.cs](../E2E/NetVsMcp.E2E.Tests/S14_Tracepoints/ManyHitsTests.cs) |

**Procedure**

1. Run hits with messages of several sizes while clients read, dump and clear.

**Expected result**: No reader and no dump misses, repeats or cuts a record.

### S14-C16 — Reply paths belong to the session the call names

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Tools | `debug_start`, `startup_project_set`, `tracepoint_data`, `tracepoint_set` |
| Execution | auto |
| C# test | [S14_Tracepoints/SetupTwoInstanceTests.cs](../E2E/NetVsMcp.E2E.Tests/S14_Tracepoints/SetupTwoInstanceTests.cs) |

**Procedure**

1. Set a tracepoint in the second instance and run its program.
2. Read the records with `session` naming the second instance, while the first one is active.

**Expected result**: The location of every record is relative to the solution of the second instance.

### S14-E09 — Clear by name, line and file

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_list`, `breakpoint_set`, `debug_start`, `debug_wait_for_break`, `tracepoint_data`, `tracepoint_data_clear`, `tracepoint_set` |
| Execution | auto |
| C# test | [S14_Tracepoints/RecordScopeContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S14_Tracepoints/RecordScopeContractTests.cs) |

**Procedure**

1. Set three tracepoints in one file and one in another, in one group. Run until each has five records.
2. Call `tracepoint_data_clear` with a line but no file, and with a name and a file at once.
3. Clear by the name of the first point, by the file and line of the second, and then by the file alone.

**Expected result**: The calls without exactly one scope fail as invalid requests and remove nothing. Each other call removes the five records of its scope and reports that number; the records of every other point stay. The points stay as well.
