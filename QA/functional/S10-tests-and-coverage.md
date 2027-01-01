# S10 Tests and coverage — functional cases

Discovery, runs, result paging, debugging tests, coverage.

12 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S10-001](#s10-001--discover-and-run-all-tests) | Discover and run all tests | P0 | positive | FX-TESTS |
| [S10-002](#s10-002--filtered-and-empty-filter-runs) | Filtered and empty-filter runs | P1 | positive | FX-TESTS |
| [S10-003](#s10-003--debug-a-test) | Debug a test | P0 | positive | FX-TESTS |
| [S10-004](#s10-004--coverage-run-results-and-file) | Coverage run, results and file | P1 | positive | FX-TESTS |
| [S10-005](#s10-005--stale-run-id) | Stale run id | P1 | negative | FX-TESTS |
| [S10-006](#s10-006--localized-dotnet-test-output-is-parsed) | Localized dotnet test output is parsed | P1 | positive | FX-LOCALE |
| [S10-C001](#s10-c001--test-explorer-ide-discovery-and-exact-native-selection) | Test Explorer: IDE discovery and exact native selection | P0 | positive | FX-CONTRACTS |
| [S10-C002](#s10-c002--test-explorer-invalid-exact-native-selection-never-broadens-execution) | Test Explorer: invalid exact native selection never broadens execution | P0 | positive | FX-CONTRACTS |
| [S10-C003](#s10-c003--test-explorer-native-debugging-reaches-the-selected-test-breakpoint) | Test Explorer: native debugging reaches the selected test breakpoint | P0 | positive | FX-CONTRACTS |
| [S10-C004](#s10-c004--testing-cli-runs-retain-parameterized-identities-failure-evidence-and-older-pages) | Testing: CLI runs retain parameterized identities failure evidence and older pages | P0 | positive | FX-CONTRACTS |
| [S10-C005](#s10-c005--testing-debug-attach-owns-the-exact-runner-host-and-preserves-an-occupied-session) | Testing: debug attach owns the exact runner host and preserves an occupied session | P0 | positive | FX-CONTRACTS |
| [S10-C006](#s10-c006--coverage-retained-run-identity-exact-line-hits-and-bounded-file-evidence) | Coverage: retained run identity exact line hits and bounded file evidence | P0 | positive | FX-CONTRACTS |
| [S10-C007](#s10-c007--testing-a-run-has-the-results-of-every-framework-of-a-project) | Testing: a run has the results of every framework of a project | P1 | positive | FX-CONTRACTS |
| [S10-C008](#s10-c008--testing-a-test-can-be-debugged-on-each-framework-of-its-project) | Testing: a test can be debugged on each framework of its project | P1 | positive | FX-CONTRACTS |

### S10-001 — Discover and run all tests

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TESTS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_discover` | `{"projectName": "${fx.testsProject}"}` | expected test names |
| 2 | `test_run_and_get_results` | `{"projectName": "${fx.testsProject}"}` | pass/fail/skip counts — capture: runId |
| 3 | `test_results_page` | `{"runId": "${runId}", "offset": 0, "maxItems": 2}` | first page — capture: page1=results.*.name |
| 4 | `test_results_page` | `{"runId": "${runId}", "offset": 2, "maxItems": 100}` | rest without overlap |

**Expected result**: Counts and failure messages match dotnet test.

**Independent oracle**: dotnet test TRX.

### S10-002 — Filtered and empty-filter runs

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TESTS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_run_and_get_results` | `{"projectName": "${fx.testsProject}", "filter": "FullyQualifiedName~Passing"}` | the batch of matching methods: passed 3 (PassingAdd, PassingConcat, PassingAddTheory), failed 0, skipped 0 |
| 2 | `test_run` | `{"projectName": "${fx.testsProject}", "filter": "FullyQualifiedName=${fx.testName}"}` | the single case passed |
| 3 | `test_run` | `{"projectName": "${fx.testsProject}", "filter": "FullyQualifiedName~Passing"}` | invalid_request: test_run takes one exact FullyQualifiedName= selector; nothing ran |
| 4 | `test_run_and_get_results` | `{"projectName": "${fx.testsProject}", "filter": "Name=NoSuchTest"}` | zero executed, not reported as passed |

**Expected result**: An empty filter is not a passing run.

### S10-003 — Debug a test

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TESTS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.testFile}", "line": "${fx.testLine}", "groupName": "${case.group}"}` | bound |
| 2 | `test_debug` | `{"projectName": "${fx.testsProject}", "filter": "FullyQualifiedName=${fx.testName}", "framework": "net10.0", "attachTimeoutSeconds": 60}` | outcome attached and processId identify the verified owned testhost (the compact attachment receipt intentionally omits runId/backend/runner details) |
| 3 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | a stop; save stopId — capture: stopId, generation |
| 4 | fixture action | — | if that stop's top frames are DebuggerBreakpoint.WaitForDebugger/Break (the documented VSTest bootstrap pause), call debug_continue once and debug_wait_for_break again; any other location is a failure |
| 5 | `debug_get_callstack` | — | top frame QaTests.CalculatorTests.PassingAdd at ${fx.testFile}:${fx.testLine} |
| 6 | `debug_stop` | — | stopped; the owned testhost ended |

**Expected result**: Breaks inside the test body.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S10-004 — Coverage run, results and file

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-TESTS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_coverage_run` | `{"projectName": "${fx.testsProject}"}` | run id — capture: runId |
| 2 | `test_coverage_results` | `{"runId": "${runId}", "maxFiles": 10}` | per-file coverage |
| 3 | `test_coverage_file` | `{"runId": "${runId}", "path": "${fx.coveredFile}", "maxLines": 50}` | line hits |

**Expected result**: Covered and uncovered lines match the test design.

### S10-005 — Stale run id

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-TESTS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_results_page` | `{"runId": "missing-run"}` | unknown run |
| 2 | `test_coverage_results` | `{"runId": "missing-run"}` | unknown run |

**Expected result**: Unknown ids are rejected.

### S10-006 — Localized dotnet test output is parsed

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | csharp |
| Execution | auto |
| Related | S19 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_discover` | `{"projectName": "${fx.testsProject}"}` | tests found under a non-English Windows display language |

**Expected result**: Discovery works when the OS/VS language is not English.

### S10-C001 — Test Explorer: IDE discovery and exact native selection

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S10_UnitTests/TestExplorerContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S10_UnitTests/TestExplorerContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Native IDs/FQNs were not returned.
- IDE run did not complete.
- Native parameterized selection broadened or lost its exact row.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S10-C002 — Test Explorer: invalid exact native selection never broadens execution

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S10_UnitTests/TestExplorerContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S10_UnitTests/TestExplorerContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- An unknown native ID unexpectedly ran tests.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S10-C003 — Test Explorer: native debugging reaches the selected test breakpoint

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S10_UnitTests/TestExplorerContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S10_UnitTests/TestExplorerContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Native failure case was not discovered.
- Debug handoff did not distinguish acceptance from attachment.
- The accepted debug launch did not reach an inspectable pause.
- IDE debug did not reach the selected test method.
- Unexpected debugger pause after the selected test breakpoint.
- Debug result lost the test failure evidence.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S10-C004 — Testing: CLI runs retain parameterized identities failure evidence and older pages

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S10_UnitTests/TestResultContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S10_UnitTests/TestResultContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- CLI discovery did not identify the four controlled cases.
- Single test run did not return one passing row.
- Passing/parameterized fixture run did not complete.
- Parameterized cases do not have distinct result identities.
- A newer run replaced older results or changed stable case fingerprints.
- Test failure was mislabeled as runner unavailability.
- Structured failure identity/stack evidence is missing.
- No matching tests were reported as a passing run.
- Runner/build failure was confused with a failed test case.
- Pushed test completion did not match the retained run.
- Unknown result history did not return an explicit recovery error.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S10-C005 — Testing: debug attach owns the exact runner host and preserves an occupied session

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S10_UnitTests/TestResultContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S10_UnitTests/TestResultContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Verified testhost attach failed.
- Owned test pause inspection failed.
- Intended test-method pause inspection failed.
- Owned test did not reach its controlled breakpoint.
- The paused frame does not identify the intended test case.
- Attached target does not match the returned verified host.
- Rejected test debugging changed the original attached target.
- The refused restart changed the original attached target.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S10-C006 — Coverage: retained run identity exact line hits and bounded file evidence

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S10_UnitTests/TestCoverageContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S10_UnitTests/TestCoverageContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Coverage fixture did not build.
- Coverage run did not complete with a retained identity.
- Missing: both covered and uncovered production lines.
- Retained coverage changed run identity.
- Coverage did not identify the controlled production file.
- Exact branch line hits were lost or came from another run.
- Bounded line evidence exceeded its budget or changed run.
- Coverage inspection mutated retained evidence.
- The coverage fixture cannot be restored.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S10-C007 — Testing: a run has the results of every framework of a project

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `solution_add_project`, `test_results_page`, `test_run_and_get_results` |
| Execution | auto |
| C# test | [S10_UnitTests/MultiTargetContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S10_UnitTests/MultiTargetContractTests.cs) |

**Procedure**

1. Add a test project for `net10.0` and `net472`, with one test for both and one for .NET Framework only.
2. Run all its tests and read the results.

**Expected result**: The run has three results: two of the first test and one of the second.

### S10-C008 — Testing: a test can be debugged on each framework of its project

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_set`, `debug_continue`, `debug_evaluate`, `debug_status`, `debug_wait_for_break`, `solution_add_project`, `test_debug` |
| Execution | auto |
| C# test | [S10_UnitTests/MultiTargetContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S10_UnitTests/MultiTargetContractTests.cs) |

**Procedure**

1. Add a test project for `net10.0` and `net472`, and set a breakpoint in a test.
2. Debug the test with `framework` `net472`, and then with `net10.0`.

**Expected result**: Each time the debugger stops in the test, and the program's own version shows that it runs on the chosen framework.
