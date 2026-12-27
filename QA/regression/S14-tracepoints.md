# S14 Tracepoints — regression cases

Creation, formatting, side effects and VS hand-off, retention, files, dumps, lifecycle.

8 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-001](#reg-001--refused-call-is-recorded-from-the-first-hit) | Refused call is recorded from the first hit | P0 | regression | FX-TP |
| [REG-002](#reg-002--values-whose-type-changes-between-hits) | Values whose type changes between hits | P0 | regression | FX-TP |
| [REG-003](#reg-003--case-insensitive-group-dump) | Case-insensitive group dump | P0 | regression | FX-TP |
| [REG-004](#reg-004--hand-off-messages-keep-their-thread) | Hand-off messages keep their thread | P0 | regression | FX-TP |
| [REG-005](#reg-005--side-effects-run-once-with-hand-off) | Side effects run once with hand-off | P0 | regression | FX-TP |
| [REG-017](#reg-017--column-and-camelcase-jsonl) | Column and camelCase JSONL | P0 | regression | FX-TP |
| [REG-018](#reg-018--collection-status-after-debug-stop) | Collection status after debug stop | P0 | regression | FX-TP |
| [REG-026](#reg-026--dump-exports-only-the-removed-group) | Dump exports only the removed group | P0 | regression | FX-TP |

### REG-001 — Refused call is recorded from the first hit

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | R01: a tracepoint whose message calls a method recorded an error on its first hit; only later hits got the value. |
| Fixed in | ebfa230 |
| Defect status | fixed |
| Related | S14-C10 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "s={whenOff.ToString()}", "groupName": "reg001"}` | — |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "reg001", "maxRecords": 500}` | 10 records; hit 1..10 all show the real value |
| 8 | fixture action | — | compare with the oracle: one record per visit token; the first record is not an error |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |
| 11 | `tracepoint_remove` | `{"groupName": "reg001"}` | — |

**Expected result**: Every record, including the first, equals the native VS rendering.

**Independent oracle**: Native VS reference run; oracle values.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=reg001) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=reg001) then tracepoint_data(groupName=reg001) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-002 — Values whose type changes between hits

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | R02: after a first hit with a simple value, later DateTimeOffset values showed only the type name. |
| Fixed in | ebfa230 |
| Defect status | fixed |
| Related | S14-C11 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "value={value}", "groupName": "reg002"}` | — |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "reg002", "maxRecords": 500}` | 10 records; DateTimeOffset hits in full |
| 8 | fixture action | — | compare with the oracle: by i%5 the value is null, i, the full DateTimeOffset, Custom<8>, "text<i>" |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: Each hit matches the native reference for its own runtime type.

**Independent oracle**: Oracle tokens per iteration.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=reg002) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=reg002) then tracepoint_data(groupName=reg002) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-003 — Case-insensitive group dump

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | R03: a removal dump missed retained records whose group differed only in case. |
| Fixed in | 370d740 |
| Defect status | fixed |
| Related | S14-G07 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "p{i}", "groupName": "reg003-Pricing"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "o{i}", "groupName": "reg003-other"}` | point created |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_remove` | `{"groupName": "reg003-Pricing"}` | the Pricing point removed; its 5 records stay retained |
| 9 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "P{i}", "groupName": "reg003-PRICING"}` | the same location recreated in group spelled PRICING (same generated name) |
| 10 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 11 | `tracepoint_data` | `{"groupName": "reg003-pRiCiNg", "maxRecords": 500}` | 10 records: p0..p4 then P0..P4 |
| 12 | `tracepoint_remove` | `{"groupName": "reg003-PRICING", "filePath": "${run.root}/reg003.jsonl"}` | dumpedRecords 10 with the live point's exact spelling (the defect dumped 5) |
| 13 | `tracepoint_data` | `{"groupName": "reg003-other", "maxRecords": 500}` | the other group's 10 records (o0..o4 twice) remain |
| 14 | fixture action | — | compare: reg003.jsonl has 10 lines, p0..p4 (groupName as first spelled) then P0..P4, and no o records; the i values match the visits of the oracle's two batches |
| 15 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 16 | `debug_status` | — | design mode: the debug session ended with the program |
| 17 | `tracepoint_remove` | `{"groupName": "reg003-other"}` | removed |

**Expected result**: Dump holds the history of both group spellings of the same point and excludes other groups.

**Independent oracle**: JSONL lines against the oracle batches.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=reg003-Pricing) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=reg003-other) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=reg003-PRICING) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=reg003-Pricing) then tracepoint_data(groupName=reg003-Pricing) returns 0 records [the fixture's session]; tracepoint_data_clear(groupName=reg003-other) then tracepoint_data(groupName=reg003-other) returns 0 records [the fixture's session]; tracepoint_data_clear(groupName=reg003-PRICING) then tracepoint_data(groupName=reg003-PRICING) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-004 — Hand-off messages keep their thread

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | A hand-off message could be attached to a pending hit of a different known thread. |
| Fixed in | ebfa230 |
| Defect status | fixed |
| Related | S14-C06 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpThreadLine}", "message": "{whenOff} {token}", "groupName": "reg004"}` | — |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `threads 4 25` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "reg004", "maxRecords": 500}` | 100 records |
| 8 | fixture action | — | compare with the oracle: every record's threadId equals the osTid of its own token's thread-visit record |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: No record carries another thread's token.

**Independent oracle**: Oracle thread tokens.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=reg004) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=reg004) then tracepoint_data(groupName=reg004) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-005 — Side effects run once with hand-off

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | Side effects in a handed-off message could run twice. |
| Fixed in | ebfa230 |
| Defect status | fixed |
| Related | S14-C01, S14-C02, S14-C03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{count++} {whenOff}", "groupName": "reg005"}` | — |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "{whenOff} {count++}", "groupName": "reg005"}` | — |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "reg005", "maxRecords": 500}` | 20 records |
| 9 | fixture action | — | compare with the oracle: count rose by exactly 20 (2 per visit, one per point) between batch-begin and batch-end |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: count advances by exactly the number of hits, in both expression orders.

**Independent oracle**: Final counter in the oracle file.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=reg005) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=reg005) then tracepoint_data(groupName=reg005) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-017 — Column and camelCase JSONL

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | Tracepoint records lacked the column and JSONL files used PascalCase keys. |
| Fixed in | 370d740 |
| Defect status | fixed |
| Related | S14-F01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "reg017", "filePath": "${run.root}/reg017.jsonl"}` | — |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "{i}", "groupName": "reg017"}` | — |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "reg017", "maxRecords": 500}` | 10 memory records, each with a column |
| 9 | fixture action | — | compare: reg017.jsonl has 10 lines; their keys are camelCase and equal the memory records' keys except the source path, which file records omit (no `file` key); every line carries the column; i = 0..9 as in the oracle |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: Records carry the breakpoint's column; JSONL keys equal tracepoint_data's.

**Independent oracle**: JSONL lines.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=reg017) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=reg017) then tracepoint_data(groupName=reg017) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-018 — Collection status after debug stop

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | collectionStatus stayed 'collecting' after debugging ended. |
| Fixed in | 370d740 |
| Defect status | fixed |
| Related | S14-H01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "reg018"}` | — |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "reg018"}` | collecting |
| 8 | fixture action | — | compare with the oracle: 10 records for the 10 visits |
| 9 | `debug_stop` | — | — |
| 10 | `tracepoint_data` | `{"groupName": "reg018"}` | waitingForDebugger; records kept |

**Expected result**: Status follows the debugging session.

**Independent oracle**: tracepoint_data.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=reg018) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=reg018) then tracepoint_data(groupName=reg018) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-026 — Dump exports only the removed group

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | A removal dump exported other groups' records that shared the VS-generated name. |
| Fixed in | 370d740 |
| Defect status | fixed |
| Related | S14-G02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "a{i}", "groupName": "reg026-a"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_remove` | `{"groupName": "reg026-a"}` | removed; its 5 records stay retained |
| 8 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "b{i}", "groupName": "reg026-b"}` | the same location in another group: the same VS-generated name |
| 9 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 10 | `tracepoint_remove` | `{"groupName": "reg026-b", "filePath": "${run.root}/reg026.jsonl"}` | dumpedRecords 5: only group b |
| 11 | `tracepoint_data` | `{"groupName": "reg026-a", "maxRecords": 500}` | group a's 5 records are still retained |
| 12 | fixture action | — | compare with the oracle: reg026.jsonl has exactly b0..b4, no a records |
| 13 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 14 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: Only the removed group's records are in the dump, though both groups share the generated name.

**Independent oracle**: JSONL lines against the oracle batches.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=reg026-a) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=reg026-b) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=reg026-a) then tracepoint_data(groupName=reg026-a) returns 0 records [the fixture's session]; tracepoint_data_clear(groupName=reg026-b) then tracepoint_data(groupName=reg026-b) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.
