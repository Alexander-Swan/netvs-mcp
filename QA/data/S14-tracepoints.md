# S14 Tracepoints — data cases

Creation, formatting, side effects and VS hand-off, retention, files, dumps, lifecycle.

25 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S14-B07](#s14-b07--empty-and-very-long-messages) | Empty and very long messages | P1 | positive | FX-TP |
| [S14-DT01](#s14-dt01--unicode-and-64-kib-messages-in-memory-and-jsonl) | Unicode and 64 KiB messages in memory and JSONL | P1 | positive | FX-TP |
| [S14-E01](#s14-e01--selectors) | Selectors | P0 | positive | FX-TP |
| [S14-E02](#s14-e02--paging-bounds) | Paging bounds | P0 | positive | FX-TP |
| [S14-E03](#s14-e03--immutable-repeated-reads) | Immutable repeated reads | P1 | positive | FX-TP |
| [S14-E04](#s14-e04--cursors-across-gaps-and-new-hits) | Cursors across gaps and new hits | P1 | positive | FX-TP |
| [S14-E06](#s14-e06--old-cursors-after-a-partial-clear) | Old cursors after a partial clear | P1 | state | FX-TP |
| [S14-E07](#s14-e07--history-after-breakpoint-removal) | History after breakpoint removal | P1 | state | FX-TP |
| [S14-E08](#s14-e08--retention-beyond-default-counts) | Retention beyond default counts | P2 | positive | FX-TP |
| [S14-F01](#s14-f01--jsonl-shape-camelcase-column-no-absolute-file) | JSONL shape: camelCase, column, no absolute file | P0 | positive | FX-TP |
| [S14-F02](#s14-f02--shared-normalized-destinations) | Shared normalized destinations | P1 | positive | FX-TP |
| [S14-F03](#s14-f03--file-backed-hits-are-absent-from-memory) | File-backed hits are absent from memory | P1 | positive | FX-TP |
| [S14-F04](#s14-f04--live-tail-during-writes) | Live tail during writes | P1 | positive | FX-TP |
| [S14-F05](#s14-f05--invalid-destinations) | Invalid destinations | P1 | negative | FX-TP |
| [S14-F06](#s14-f06--writer-failure-and-saturation-automated) | Writer failure and saturation (automated) | P1 | positive | FX-TP |
| [S14-F07](#s14-f07--file-drain-on-program-exit) | File drain on program exit | P1 | state | FX-TP |
| [S14-F08](#s14-f08--recovery-after-file-failure) | Recovery after file failure | P2 | state | FX-TP |
| [S14-F09](#s14-f09--file-drain-on-debug-stop) | File drain on debug stop | P1 | state | FX-TP |
| [S14-F10](#s14-f10--file-drain-across-a-debug-restart) | File drain across a debug restart | P1 | state | FX-TP |
| [S14-F11](#s14-f11--file-drain-on-visual-studio-shutdown) | File drain on Visual Studio shutdown | P1 | state | FX-TP |
| [S14-G02](#s14-g02--memory-dump-on-removal) | Memory dump on removal | P0 | positive | FX-TP |
| [S14-G03](#s14-g03--mixed-memoryfile-group-dump) | Mixed memory/file group dump | P1 | positive | FX-TP |
| [S14-G04](#s14-g04--invalid-dump-destinations) | Invalid dump destinations | P1 | negative | FX-TP |
| [S14-G05](#s14-g05--hits-during-a-dump) | Hits during a dump | P2 | state | FX-TP |
| [S14-G06](#s14-g06--repeated-dumps-append) | Repeated dumps append | P2 | positive | FX-TP |

### S14-B07 — Empty and very long messages

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#B07 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{big64k}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 3` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 3 records, one per visit token — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: each message holds 65,536 x characters, or reports truncation explicitly |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section B row B07.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-DT01 — Unicode and 64 KiB messages in memory and JSONL

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{unicodeText} {big64k}", "groupName": "${case.group}", "filePath": "${run.root}/d01.jsonl"}` | — |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "{unicodeText} {big64k}", "groupName": "${case.group}"}` | — |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 3` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 3 memory records |
| 9 | fixture action | — | compare: d01.jsonl has 3 lines; for each visit token the file and memory messages are byte-identical, hold the full unicodeText (including the surrogate pair) and 65,536 x characters, or report truncation explicitly |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: Both stores hold byte-identical text per hit.

**Independent oracle**: Oracle file values.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-E01 — Selectors

| Field | Value |
|---|---|
| Area | Data |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#E01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created — capture: tpName |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | `tracepoint_data` | `{"name": "${tpName}", "maxRecords": 500}` | the same 10 records |
| 9 | `tracepoint_data` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "maxRecords": 500}` | the same 10 records |
| 10 | fixture action | — | compare with the oracle: the group, name and location selectors return the same 10 records |
| 11 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 12 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section E row E01.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-E02 — Paging bounds

| Field | Value |
|---|---|
| Area | Data |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#E02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 600` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 500 records and nextSequence — capture: nextSequence |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 1}` | 1 record |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}", "afterSequence": "${nextSequence}", "maxRecords": 500}` | the remaining 100 |
| 10 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 501}` | rejected |
| 11 | `tracepoint_data` | `{"groupName": "${case.group}", "afterSequence": -1}` | rejected |
| 12 | fixture action | — | compare with the oracle: pages hold every one of the 600 visit tokens exactly once |
| 13 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 14 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section E row E02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-E03 — Immutable repeated reads

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#E03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | identical |
| 9 | fixture action | — | compare with the oracle: a second read returns identical records and sequences |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section E row E03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-E04 — Cursors across gaps and new hits

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#E04 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | 10 records, one per visit token of the batch, in visit order — capture: nextSequence |
| 8 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}", "afterSequence": "${nextSequence}", "maxRecords": 500}` | only the 10 newer records |
| 10 | fixture action | — | compare with the oracle: the newer records carry the second batch's tokens |
| 11 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 12 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section E row E04.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-E06 — Old cursors after a partial clear

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#E06 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 5}` | 5 records — capture: oldCursor=nextSequence |
| 8 | `tracepoint_data_clear` | `{"groupName": "${case.group}"}` | — |
| 9 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 10 | `tracepoint_data` | `{"groupName": "${case.group}", "afterSequence": "${oldCursor}", "maxRecords": 500}` | truncated=true; only the second batch's 10 records |
| 11 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 12 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section E row E06.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-E07 — History after breakpoint removal

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#E07 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_remove` | `{"groupName": "${case.group}"}` | removed |
| 8 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | still the first 5 records; none from the second batch — capture: nextSequence |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section E row E07.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-E08 — Retention beyond default counts

| Field | Value |
|---|---|
| Area | Data |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#E08 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 1200` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | retainedRecords as documented (more than 1100) — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: the retained records are the newest visits |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section E row E08.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-F01 — JSONL shape: camelCase, column, no absolute file

| Field | Value |
|---|---|
| Area | Data |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F01 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}", "filePath": "${run.root}/f01.jsonl"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | no in-memory records — capture: nextSequence |
| 8 | fixture action | — | compare with the oracle: f01.jsonl has 10 lines that parse; keys camelCase; column present; NO `file` key (file records omit the source path; name and line identify the source); no null-valued keys; i = 0..9 |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F01.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-F02 — Shared normalized destinations

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "a", "groupName": "${case.group}", "filePath": "${run.root}/F02.jsonl"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "b", "groupName": "${case.group}", "filePath": "${run.root}/./f02.JSONL"}` | point created |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | no in-memory records — capture: nextSequence |
| 9 | fixture action | — | compare with the oracle: one file with 20 complete lines (10 a, 10 b); no interleaved partial lines |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-F03 — File-backed hits are absent from memory

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}", "filePath": "${run.root}/f03.jsonl"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | no in-memory records — capture: nextSequence |
| 8 | `tracepoint_data_clear` | `{"groupName": "${case.group}"}` | nothing to remove; file untouched |
| 9 | fixture action | — | compare with the oracle: f03.jsonl still has 10 lines after the clear |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-F04 — Live tail during writes

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F04 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{token}", "groupName": "${case.group}", "filePath": "${run.root}/f04.jsonl"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append `run 2000` to ${fx.gate}; while it runs, read f04.jsonl at least 5 times |
| 7 | fixture action | — | every read returns only complete JSON lines; the final file has the 2000 tokens exactly once |
| 8 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 9 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F04.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-F05 — Invalid destinations

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F05 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "x", "groupName": "${case.group}", "filePath": "relative.jsonl"}` | rejected |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "x", "groupName": "${case.group}", "filePath": "${run.root}"}` | directory rejected |
| 3 | `breakpoint_group_list` | `{"groupName": "${case.group}"}` | no point was created |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F05.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}.

### S14-F06 — Writer failure and saturation (automated)

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | automated-unit |
| Related | ../specifications/tracepoint-matrix.md#F06 |

**Procedure**

1. Automated: run the TracepointFileWriter tests with an injected slow/failing stream (queue > 4096 pending, I/O failure, disk-full).
2. Pass: no callback blocks on disk, growth is bounded, collectionError reports the incomplete capture.

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F06.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

### S14-F07 — File drain on program exit

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F07 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{token}", "groupName": "${case.group}", "filePath": "${run.root}/f07.jsonl"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 200` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 8 | `debug_status` | — | design mode: the debug session ended with the program |
| 9 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | no in-memory records; collectionStatus waitingForDebugger; no collectionError — capture: nextSequence |
| 10 | fixture action | — | compare: once the program has exited, f07.jsonl has exactly 200 lines, each one complete JSON object ending in a newline (no partial last line); its tokens are the oracle's 200 visit tokens in order; the file is unchanged 5 s later |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F07.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-F08 — Recovery after file failure

| Field | Value |
|---|---|
| Area | Data |
| Priority | P2 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | automated-unit |
| Related | ../specifications/tracepoint-matrix.md#F08 |

**Procedure**

1. Automated: writer failure followed by recovery and restart; concurrent flush/capture/complete; drain exception.
2. Pass: no deadlock or engine fault; status describes the remaining incomplete evidence.

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F08.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

### S14-F09 — File drain on debug stop

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F09 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{token}", "groupName": "${case.group}", "filePath": "${run.root}/f09.jsonl"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 200` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `debug_stop` | — | stopped |
| 8 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | no in-memory records; collectionStatus waitingForDebugger; no collectionError — capture: nextSequence |
| 9 | fixture action | — | compare: as soon as debug_stop has returned, f09.jsonl has exactly 200 complete lines (no partial last line) holding the oracle's 200 visit tokens in order; the file is unchanged 5 s later |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F09.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-F10 — File drain across a debug restart

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F10 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{token}", "groupName": "${case.group}", "filePath": "${run.root}/f10.jsonl"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 100` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `debug_restart` | — | restarted; generation increases — capture: generation |
| 8 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} with a new PID; only that PID's records count from here on |
| 9 | fixture action | — | append the line `run 100` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |
| 12 | `tracepoint_data` | `{"groupName": "${case.group}", "maxRecords": 500}` | no in-memory records; no collectionError — capture: nextSequence |
| 13 | fixture action | — | compare: f10.jsonl has exactly 200 complete lines: the first PID's 100 tokens, then the second PID's 100, each half in order; every line of the first generation precedes the first line of the second; generation differs between the halves |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F10.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-F11 — File drain on Visual Studio shutdown

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#F11 |

**Preconditions**

- The owned Experimental VS was started with vs_launch_instance(experimental=true, solutionPath=${fx.solutionPath}) in this run; its sessionId is ${ownedSessionId}. vs_close_instance closes only such instances.

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{token}", "groupName": "${case.group}", "filePath": "${run.root}/f11.jsonl"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 100` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `vs_close_instance` | `{"sessionId": "${ownedSessionId}", "timeoutSeconds": 10}` | exited, or closePending while Visual Studio asks whether to stop debugging |
| 8 | fixture action | — | answer the owned instance's stop-debugging prompt with its first button (Yes) through dialog_list and dialog_respond; devenv exits within 60 s and its debuggee ends |
| 9 | fixture action | — | compare: after devenv has exited, f11.jsonl has exactly 100 complete lines (no partial last line) holding the oracle's 100 visit tokens in order; the file is unchanged 5 s later |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section F row F11.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: The pre-existing user VS is never touched. The case closed the owned VS instance (vs_close_instance): its points, records and debug session went with it, so nothing below applies to that instance and its old sessionId must not be reused. Launch a new owned Experimental instance (runbook §4), record its sessionId as the new ${ownedSessionId}, open ${fx.solutionPath}, and check breakpoint_list and tracepoint_data hold no group of this case there.

### S14-G02 — Memory dump on removal

| Field | Value |
|---|---|
| Area | Data |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#G02 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 10` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_remove` | `{"groupName": "${case.group}", "filePath": "${run.root}/g02.jsonl"}` | dumpedRecords 10 and throughSequence |
| 8 | fixture action | — | g02.jsonl has the 10 records i = 0..9; throughSequence equals the last record's sequence |
| 9 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 10 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section G row G02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-G03 — Mixed memory/file group dump

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#G03 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "m{i}", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine2}", "message": "f{i}", "groupName": "${case.group}", "filePath": "${run.root}/g03-file.jsonl"}` | point created |
| 3 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 4 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 5 | `debug_start` | — | outcome running — capture: generation |
| 6 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 7 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 8 | `tracepoint_remove` | `{"groupName": "${case.group}", "filePath": "${run.root}/g03.jsonl"}` | dumpedRecords 5 |
| 9 | fixture action | — | g03.jsonl has only the 5 memory records m0..m4; g03-file.jsonl has f0..f4 once |
| 10 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 11 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section G row G03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S14-G04 — Invalid dump destinations

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#G04 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | `tracepoint_remove` | `{"groupName": "${case.group}", "filePath": "Z:/no/dir/g04.jsonl"}` | rejected: the folder does not exist |
| 3 | `tracepoint_remove` | `{"groupName": "${case.group}", "filePath": "${run.root}"}` | rejected: a folder is not a file |
| 4 | `breakpoint_group_list` | `{"groupName": "${case.group}"}` | the point is kept |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section G row G04.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}.

### S14-G05 — Hits during a dump

| Field | Value |
|---|---|
| Area | Data |
| Priority | P2 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | automated-unit |
| Related | ../specifications/tracepoint-matrix.md#G05 |

**Procedure**

1. Live + automated: produce hits continuously while tracepoint_remove(groupName, filePath) runs; repeat with cancellation before and during the dump.
2. Pass: no wrong-point deletion, no corrupt line, no hidden loss; the documented snapshot cutoff explains every record.

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section G row G05.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

### S14-G06 — Repeated dumps append

| Field | Value |
|---|---|
| Area | Data |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | auto |
| Related | ../specifications/tracepoint-matrix.md#G06 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 2 | fixture action | — | create ${fx.gate} if it is missing (an existing one is fine: lines present at startup are ignored) |
| 3 | `startup_project_set` | `{"projectName": "${fx.tpProject}"}` | startup project set |
| 4 | `debug_start` | — | outcome running — capture: generation |
| 5 | fixture action | — | wait (max 30 s) for a new `ready` record in ${fx.oracleGlob} (written after the gate's existing lines are counted; never append a command before it); for QaVb the `start` record must say `gated: true`. Save its `pid` as ${processId}; only records of this PID count from here on |
| 6 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 7 | `tracepoint_remove` | `{"groupName": "${case.group}", "filePath": "${run.root}/g06.jsonl"}` | dumpedRecords 5 |
| 8 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.tpLine}", "message": "{i}", "groupName": "${case.group}"}` | point created |
| 9 | fixture action | — | append the line `run 5` to ${fx.gate}; wait (max 60 s) until ${fx.oracleGlob} has the matching new `batch-end` record; keep this batch's `batch-begin`/`batch-end` counters and its visit tokens |
| 10 | `tracepoint_remove` | `{"groupName": "${case.group}", "filePath": "${run.root}/g06.jsonl"}` | dumpedRecords 10: removal keeps retained history, so the second dump holds the first batch's 5 records again plus the 5 new ones |
| 11 | fixture action | — | g06.jsonl has 15 lines: the first dump's 5 lines unchanged, then the second dump's 10 (appended, never rewritten); the second dump's sequences are the first batch's followed by the second batch's |
| 12 | fixture action | — | append `exit` to ${fx.gate}; wait for the `exit` record in ${fx.oracleGlob} and for the process to end |
| 13 | `debug_status` | — | design mode: the debug session ended with the program |

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section G row G06.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.
