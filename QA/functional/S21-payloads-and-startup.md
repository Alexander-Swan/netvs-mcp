# S21 Performance — functional cases

The data that the performance cases only measure.

2 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S21-005](#s21-005--large-payloads-are-complete-or-say-that-they-are-cut) | Large payloads are complete or say that they are cut | P1 | positive | FX-FULL |
| [S21-006](#s21-006--the-release-host-starts-answers-and-ends) | The Release host starts, answers and ends | P1 | positive | FX-FULL |

### S21-005 — Large payloads are complete or say that they are cut

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Tools | `debug_eval_many`, `document_read`, `find_in_files`, `tracepoint_data` |
| Execution | auto |
| C# test | [S21_Performance/PayloadTests.cs](../E2E/NetVsMcp.E2E.Tests/S21_Performance/PayloadTests.cs) |

**Procedure**

1. Read documents, search results, evaluations and tracepoint messages of many sizes, once each.

**Expected result**: Every reply is complete or says that it is cut.

### S21-006 — The Release host starts, answers and ends

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Execution | auto |
| C# test | [S21_Performance/PayloadTests.cs](../E2E/NetVsMcp.E2E.Tests/S21_Performance/PayloadTests.cs) |

**Procedure**

1. Start the Release test host once and send it requests.

**Expected result**: The host starts, answers and ends.
