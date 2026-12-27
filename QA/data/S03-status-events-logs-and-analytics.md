# S03 Status, events, logs and analytics — data cases

Status/snapshot reads, event cursors, logs and usage counters.

3 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S03-002](#s03-002--event-cursor-paging-and-waiting) | Event cursor paging and waiting | P0 | positive | FX-CONSOLE |
| [S03-003](#s03-003--stale-and-ahead-event-cursors) | Stale and ahead event cursors | P1 | negative | FX-CONSOLE |
| [S03-DT01](#s03-dt01--usage-counters-are-exact-under-concurrent-calls) | Usage counters are exact under concurrent calls | P1 | positive | FX-CONSOLE |

### S03-002 — Event cursor paging and waiting

| Field | Value |
|---|---|
| Area | Data |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_events` | — | the current cursor: epoch and watermark; save them as ${epoch} and ${nextSequence} — capture: epoch, nextSequence, nextSequence=watermark |
| 2 | fixture action | — | from a second MCP client on the same endpoint, start vs_events(epoch=${epoch}, afterSequence=${nextSequence}, timeoutSeconds=30) and keep it waiting; record when it started |
| 3 | `build_solution` | `{"waitForBuildToFinish": true}` | succeeded — capture: buildOperationId=buildId |
| 4 | fixture action | — | the second client's waiting call returned before its 30 s timeout, right after the build started, with a build.started event (sequence ${nextSequence}+1 or later) and requiresReconciliation=false |
| 5 | `vs_events` | `{"epoch": "${epoch}", "afterSequence": "${nextSequence}", "maxItems": 1}` | exactly one event: build.started, with the build's operationId; save its sequence as ${pageEnd} — capture: pageEnd, pageEnd=events.[0].sequence |
| 6 | `vs_events` | `{"epoch": "${epoch}", "afterSequence": "${pageEnd}", "maxItems": 1000}` | (afterSequence = the previous page's last sequence) build.completed with the same operationId, then nothing older; sequences strictly increase and no event repeats across the two pages; save the last sequence as ${pageEnd} — capture: pageEnd, pageEnd=events.[-1].sequence |
| 7 | `vs_events` | `{"epoch": "${epoch}", "afterSequence": "${pageEnd}", "timeoutSeconds": 0}` | no events: the cursor is at the end |

**Expected result**: Cursor reads are exclusive and ordered; a waiting reader wakes on the build's events; paging loses and repeats nothing.

**Independent oracle**: build.started/build.completed operation ids against the build.

### S03-003 — Stale and ahead event cursors

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_events` | — | the current cursor; save epoch and watermark as ${epoch} and ${watermark} — capture: epoch, watermark |
| 2 | `vs_events` | `{"epoch": "stale-epoch", "afterSequence": 0}` | requiresReconciliation=true and no events |
| 3 | `vs_events` | `{"epoch": "${epoch}", "afterSequence": 999999999}` | requiresReconciliation=true and no events (ahead of the watermark) |
| 4 | `vs_events` | `{"epoch": "${epoch}", "afterSequence": "${watermark}"}` | requiresReconciliation=false; no events |
| 5 | `vs_events` | `{"epoch": "${epoch}", "afterSequence": -1}` | rejected: invalid event cursor |

**Expected result**: Invalid cursors never return events; the documented reconciliation flag is set instead.

### S03-DT01 — Usage counters are exact under concurrent calls

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_get_usage_summary` | `{"toolName": "vs_ping", "groupBy": "tool"}` |  — capture: before, before=..callCount |
| 2 | `vs_ping` | — | called 200 times from 8 clients |
| 3 | `vs_get_usage_summary` | `{"toolName": "vs_ping", "groupBy": "tool"}` | before + 200 |

**Expected result**: No lost or duplicated counts.
