# S10 Tests and coverage — data cases

Discovery, runs, result paging, debugging tests, coverage.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S10-DT01](#s10-dt01--test-result-paging-is-complete) | Test result paging is complete | P1 | positive | FX-TESTS |

### S10-DT01 — Test result paging is complete

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TESTS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_run_and_get_results` | `{"projectName": "${fx.testsProject}"}` |  — capture: runId |
| 2 | `test_results_page` | `{"runId": "${runId}", "offset": 0, "maxItems": 1}` |  — capture: page1=results.*.name |
| 3 | `test_results_page` | `{"runId": "${runId}", "offset": 1, "maxItems": 100}` | — |

**Expected result**: Pages concatenate to the full result set without duplicates.

**Independent oracle**: TRX from dotnet test.
