# S21 Performance — performance and reliability cases

Read throughput, workflow timings, payload scaling, startup.

4 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S21-001](#s21-001--read-throughput-125-instances-x-14816-clients) | Read throughput 1/2/5 instances x 1/4/8/16 clients | P1 | perf | FX-MULTI |
| [S21-002](#s21-002--workflow-timings-open-search-editbuildtest-debug-uiweb) | Workflow timings (open, search, edit/build/test, debug, UI/web) | P1 | perf | FX-MULTI |
| [S21-003](#s21-003--payload-scaling-documents-results-batches-tracepoint-messages) | Payload scaling: documents, results, batches, tracepoint messages | P1 | perf | FX-MULTI |
| [S21-004](#s21-004--cold-and-warm-startup-5-owned-launches) | Cold and warm startup, 5 owned launches | P1 | perf | FX-MULTI |

### S21-001 — Read throughput 1/2/5 instances x 1/4/8/16 clients

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | perf |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |
| Channel | Release only, see [release-only tests](../RUNBOOK.md#release-only-tests) |

**Procedure**

1. Start the router driver `QA/harness/drivers/NetVsMcp.Router.Qa` against the installed Release build.
2. Read with 1, 2 and 5 instances and 1, 4, 8 and 16 clients each, three times per combination.
3. Compare the medians with an earlier run (`NETVSMCP_E2E_ROUTER_BASELINE`). It fails if p95 is worse by more than 20% and 10 ms, or throughput drops by more than 20%.

**Expected result**: Medians of 3 runs within budgets or 'baseline not established'.

**Independent oracle**: Raw latency/resource rows.

### S21-002 — Workflow timings (open, search, edit/build/test, debug, UI/web)

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | perf |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. Repeat 3 times each, timing every step: solution_open + solution_overview; find_in_files + code_find_references; edit_preview + edit_approve + build_solution(wait) + test_run_and_get_results; debug_start + debug_wait_for_break + debug_step x5 + debug_get_locals + debug_restart; ui_snapshot + ui_click; web_connect + web_dom_query + web_element_click.
2. Record per-step and total latency in perf/workflows.jsonl with the outcome of each step.
3. Compare medians with the previous candidate; do not apply read-latency budgets to builds or tests.

**Expected result**: Medians of 3 runs within budgets or 'baseline not established'.

**Independent oracle**: Raw latency/resource rows.

### S21-003 — Payload scaling: documents, results, batches, tracepoint messages

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | perf |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. document_read of 1 KB, 1 MB and 10 MB files; find_in_files returning 10, 1,000 and 10,000 hits; debug_eval_many with 1, 50 and 200 expressions; tracepoint_data pages of 1, 100 and 500 records; tracepoint messages of 1, 7 and 20 values and of 1 KiB and 64 KiB.
2. Record p50/p95/p99/max, response bytes and truncation flags. Any silent truncation fails the case.

**Expected result**: Medians of 3 runs within budgets or 'baseline not established'.

**Independent oracle**: Raw latency/resource rows.

### S21-004 — Cold and warm startup, 5 owned launches

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | perf |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. Start the Release test host five times.
2. Measure from before the process starts until it serves the port, then the first `initialize`, `tools/list`, a repeated `initialize` and the memory.

**Expected result**: Medians of 3 runs within budgets or 'baseline not established'.

**Independent oracle**: Raw latency/resource rows.
