# S20 Usage-style workflows — functional cases

End-to-end task sequences in several client styles.

7 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S20-001](#s20-001--guided-beginner-discover-preview-approve-build-test-debug-clean-up) | Guided beginner: discover, preview, approve, build, test, debug, clean up | P1 | workflow | FX-FULL |
| [S20-002](#s20-002--expert-concise-calls-with-defaults-then-explicit-routes) | Expert concise calls with defaults, then explicit routes | P1 | workflow | FX-FULL |
| [S20-003](#s20-003--chatty-inspection-tiny-pages-and-frequent-status-calls) | Chatty inspection: tiny pages and frequent status calls | P1 | workflow | FX-FULL |
| [S20-004](#s20-004--bulk-work-eval-many-large-files-500-record-pages) | Bulk work: eval-many, large files, 500-record pages | P1 | workflow | FX-FULL |
| [S20-005](#s20-005--concurrent-clients-2-then-4816-readers-with-scoped-writes) | Concurrent clients: 2 then 4/8/16 readers with scoped writes | P1 | workflow | FX-FULL |
| [S20-006](#s20-006--interrupt-and-recover-cancel-disconnect-uncertain-retries) | Interrupt and recover: cancel, disconnect, uncertain retries | P1 | workflow | FX-FULL |
| [S20-007](#s20-007--stateful-investigation-survives-a-router-only-handoff) | Stateful investigation survives a router-only handoff | P1 | workflow | FX-FULL |

### S20-001 — Guided beginner: discover, preview, approve, build, test, debug, clean up

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | workflow |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | semi |
| Usage style | guided |

**Procedure**

1. S01-002
2. S01-003
3. S04-001
4. S06-003
5. S07-001
6. S10-001
7. S11-001
8. SMK-015
9. Repeat the whole sequence three times; the end state must be identical each time.

**Expected result**: Deterministic end state; repeated three times.

**Independent oracle**: Per-step assertions of the referenced suites.

### S20-002 — Expert concise calls with defaults, then explicit routes

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | workflow |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | semi |
| Usage style | expert |

**Procedure**

1. S02-001 with one session and no route
2. S05-001 with defaults only
3. S02-007 with explicit routes in FX-MULTI
4. Repeat the whole sequence three times; the end state must be identical each time.

**Expected result**: Deterministic end state; repeated three times.

**Independent oracle**: Per-step assertions of the referenced suites.

### S20-003 — Chatty inspection: tiny pages and frequent status calls

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | workflow |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | semi |
| Usage style | chatty |

**Procedure**

1. Interleave debug_status/vs_get_status after every call of S11-001..S11-003 and S06-003
2. Read tracepoint_data with maxRecords=1 throughout S14-E02
3. Repeat the whole sequence three times; the end state must be identical each time.

**Expected result**: Deterministic end state; repeated three times.

**Independent oracle**: Per-step assertions of the referenced suites.

### S20-004 — Bulk work: eval-many, large files, 500-record pages

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | workflow |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | semi |
| Usage style | bulk |

**Procedure**

1. S12-002 with 200 expressions
2. S05-DT01
3. S14-E02 with maxRecords=500
4. S14-B07
5. Repeat the whole sequence three times; the end state must be identical each time.

**Expected result**: Deterministic end state; repeated three times.

**Independent oracle**: Per-step assertions of the referenced suites.

### S20-005 — Concurrent clients: 2 then 4/8/16 readers with scoped writes

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | workflow |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | semi |
| Usage style | concurrent |

**Procedure**

1. Two clients run S05-001 and S06-003 on different files at once
2. 4/8/16 clients loop solution_info + document_read for 5 minutes
3. Two clients approve the same editId: exactly one succeeds
4. Repeat the whole sequence three times; the end state must be identical each time.

**Expected result**: Deterministic end state; repeated three times.

**Independent oracle**: Per-step assertions of the referenced suites.

### S20-006 — Interrupt and recover: cancel, disconnect, uncertain retries

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | workflow |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | semi |
| Usage style | interrupt |

**Procedure**

1. Cancel build_solution mid-build (S07-004)
2. Drop the client connection during tracepoint_set, then inspect breakpoint_list before retrying
3. Close the session during edit_preview; reconnect and check edit_list_pending
4. Repeat the whole sequence three times; the end state must be identical each time.

**Expected result**: Deterministic end state; repeated three times.

**Independent oracle**: Per-step assertions of the referenced suites.

### S20-007 — Stateful investigation survives a router-only handoff

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | workflow |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | semi |
| Usage style | stateful |

**Procedure**

1. Create an unsaved edit, a pending preview, a paused debugger, two watches, an event cursor and tracepoint history
2. Request a router-only handoff to another owned instance
3. All six still present and consistent on the same VS process
4. Repeat the whole sequence three times; the end state must be identical each time.

**Expected result**: Deterministic end state; repeated three times.

**Independent oracle**: Per-step assertions of the referenced suites.
