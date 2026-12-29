# S03 Status, events, logs and analytics — functional cases

Status/snapshot reads, event cursors, logs and usage counters.

6 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S03-001](#s03-001--status-and-context-snapshot) | Status and context snapshot | P0 | positive | FX-CONSOLE |
| [S03-004](#s03-004--logs-with-level-filter) | Logs with level filter | P1 | positive | FX-CONSOLE |
| [S03-005](#s03-005--usage-summary-groupings) | Usage summary groupings | P1 | positive | FX-CONSOLE |
| [S03-C001](#s03-c001--automation-capability-discovery-and-coherent-snapshot-watermark) | Automation: capability discovery and coherent snapshot watermark | P0 | positive | FX-CONTRACTS |
| [S03-C002](#s03-c002--replies-no-success-and-value-wrapper-around-a-result) | Replies: no success and value wrapper around a result | P2 | positive | FX-CONTRACTS |
| [S03-C003](#s03-c003--usage-summary-the-reply-repeats-its-filters) | Usage summary: the reply repeats its filters | P2 | positive | FX-CONSOLE |

### S03-001 — Status and context snapshot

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
| 1 | `vs_get_status` | — | solution, mode, build state |
| 2 | `vs_context_snapshot` | — | active document, selection, debugger state |

**Expected result**: Snapshot matches the IDE state set up beforehand.

**Independent oracle**: Open a known document and selection first.

### S03-004 — Logs with level filter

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
| 1 | `vs_get_logs` | `{"maxFiles": 1, "maxCharsPerFile": 4000, "minLevel": "Warning"}` | bounded, filtered text |

**Expected result**: Respects size limits and level filter.

**Independent oracle**: Compare with the log file on disk.

### S03-005 — Usage summary groupings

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
| 1 | `vs_get_usage_summary` | `{"groupBy": "tool", "includeFailures": true}` | counts per tool |
| 2 | `vs_get_usage_summary` | `{"toolName": "vs_ping"}` | single tool |
| 3 | `vs_get_usage_summary` | `{"fromDate": "2099-01-01"}` | empty future range |

**Expected result**: Counts increase by the calls made during the case.

**Independent oracle**: Call vs_ping N times, compare delta.

### S03-C001 — Automation: capability discovery and coherent snapshot watermark

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S03_Status/StatusContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S03_Status/StatusContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Broker version or routed session evidence is missing.
- Routed health evidence is missing.
- Snapshot watermark was not imported before returning.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S03-C002 — Replies: no success and value wrapper around a result

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `solution_close`, `solution_open`, `startup_project_set`, `task_list_add` |
| Execution | auto |
| C# test | [S03_Status/ReplyFormTests.cs](../E2E/NetVsMcp.E2E.Tests/S03_Status/ReplyFormTests.cs) |

**Procedure**

1. Call `startup_project_set`, `task_list_add`, `solution_close` and `solution_open`.

**Expected result**: Each call works. `task_list_add` replies `added` and `solution_close` replies `closed`, the others with the result itself, without a `success` field.

### S03-C003 — Usage summary: the reply repeats its filters

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `vs_get_usage_summary` |
| Execution | auto |
| C# test | [S03_Status/UsageFilterTests.cs](../E2E/NetVsMcp.E2E.Tests/S03_Status/UsageFilterTests.cs) |

**Procedure**

1. Call `vs_get_usage_summary` for one tool and one category.
2. Call it without filters.

**Expected result**: The first reply names the tool and the category. The second names none.
