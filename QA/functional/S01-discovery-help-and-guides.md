# S01 Discovery, help and guides — functional cases

Health, doctor, help profiles and the best-practices corpus.

7 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S01-001](#s01-001--health-and-identity) | Health and identity | P0 | positive | FX-CONSOLE |
| [S01-002](#s01-002--help-profiles-and-query) | Help profiles and query | P1 | positive | FX-NONE |
| [S01-003](#s01-003--best-practices-corpus-entrypoints-and-references) | Best-practices corpus entrypoints and references | P1 | positive | FX-NONE |
| [S01-004](#s01-004--malformed-guide-and-path-traversal) | Malformed guide and path traversal | P1 | negative | FX-NONE |
| [S01-005](#s01-005--session-tools-with-no-matching-session) | Session tools with no matching session | P1 | negative | FX-NONE |
| [S01-C001](#s01-c001--tool-list-tools-that-change-state-are-not-marked-as-read-only) | Tool list: tools that change state are not marked as read-only | P1 | negative | FX-NONE |
| [S01-C002](#s01-c002--tool-list-descriptions-name-the-fields-of-the-reply) | Tool list: descriptions name the fields of the reply | P2 | negative | FX-NONE |

### S01-001 — Health and identity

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
| 1 | `vs_ping` | — | responds: the router is running at the run's /mcp endpoint |
| 2 | `netvs_doctor` | — | healthy; every check passed; the HTTP endpoint and registration pipe are the run's channel (the candidate version is the initialize serverInfo recorded in environment.json) |
| 3 | `get_status` | — | the routed owned session: its sessionId, Visual Studio processId and solution (get_status returns session context without version lists) |

**Expected result**: Doctor and status report a healthy router on the run's channel and the owned session.

**Independent oracle**: Installed DLL hash and informational version match the candidate artifact (environment.json).

### S01-002 — Help profiles and query

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-NONE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `get_help` | — | full tool catalog across /mcp and /mcp-wu, with descriptions and each tool's endpoint — capture: fullHelpLength |
| 2 | `get_help` | `{"compact": true}` | compact listing: the same tools without descriptions, smaller than the full one |
| 3 | `get_help` | `{"query": "tracepoint"}` | only tracepoint-related tools: every listed tool names or describes tracepoints |
| 4 | `get_help` | `{"requiresVisualStudioSession": false}` | only session-less tools |

**Expected result**: Full and compact help list the combined catalogs of /mcp and /mcp-wu; filters narrow the result.

**Independent oracle**: Compare exact names with the union of both tools/list inventories and verify each tool's endpoint metadata.

### S01-003 — Best-practices corpus entrypoints and references

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-NONE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `netvs_get_best_practices` | — | lists guides |
| 2 | `netvs_get_best_practices` | `{"guide": "debug-visual-studio"}` | guide entrypoint |
| 3 | `netvs_get_best_practices` | `{"guide": "debug-visual-studio", "file": "references/tracepoint-results.md"}` | reference text |

**Expected result**: Guides and references load; links between them resolve.

**Independent oracle**: Every reference named by an entrypoint loads.

### S01-004 — Malformed guide and path traversal

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-NONE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `netvs_get_best_practices` | `{"guide": "no-such-guide"}` | actionable unknown-guide error points to no-argument discovery; it need not embed the entire guide list |
| 2 | `netvs_get_best_practices` | `{"guide": "debug-visual-studio", "file": "../../AGENTS.md"}` | rejected without the file's contents |

**Expected result**: Unknown guide and traversal are rejected without leaking files.

### S01-005 — Session tools with no matching session

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-NONE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_list_sessions` | — | the owned session only; nothing matches the routes below |
| 2 | `solution_info` | `{"sessionId": "vs-0"}` | no-session error naming vs_list_sessions, with the candidates |
| 3 | `solution_info` | `{"solutionPath": "${run.root}/fixtures/NoSuchSolution.slnx"}` | no-session error for an unknown path |

**Expected result**: Session tools fail with actionable guidance when no registered session matches the route; they never fall back to another session. (The broker is hosted by Visual Studio, so 'no VS at all' is not a reachable state.)

### S01-C001 — Tool list: tools that change state are not marked as read-only

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-NONE |
| Execution | auto |
| C# test | [S01_Discovery/AnnotationTests.cs](../E2E/NetVsMcp.E2E.Tests/S01_Discovery/AnnotationTests.cs) |

**Procedure**

1. Read the `readOnlyHint` of the tools that both endpoints list.

**Expected result**: `build_cancel`, `code_go_to_definition`, `debug_eval_many`, `debug_evaluate`, `debug_hot_reload_apply`, `debug_wait_for_break`, `document_close`, `open_relevant_files`, `symbol_context` and `test_discover` are not marked as read-only. `document_read` still is.

### S01-C002 — Tool list: descriptions name the fields of the reply

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-NONE |
| Tools | `netvs_doctor` |
| Execution | auto |
| C# test | [S01_Discovery/DescriptionTests.cs](../E2E/NetVsMcp.E2E.Tests/S01_Discovery/DescriptionTests.cs) |

**Procedure**

1. Call `netvs_doctor` and compare the reply with its description.
2. Read the descriptions of `diagnostics_binding_errors` and `test_debug`.

**Expected result**: The doctor returns successful checks, and its description does not say that they are left out. The binding errors are described as text with `metadata.matches`. The description of `test_debug` names `outcome`, `processId` and `metadata.nextActions`.
