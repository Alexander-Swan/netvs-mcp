# S10 Tests and coverage — regression cases

Discovery, runs, result paging, debugging tests, coverage.

2 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-013](#reg-013--test-discovery-under-a-non-english-os-language) | Test discovery under a non-English OS language | P0 | regression | FX-LOCALE |
| [REG-023](#reg-023--native-discovery-with-no-cases) | Native discovery with no cases | P0 | regression | FX-TESTS |

### REG-013 — Test discovery under a non-English OS language

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-LOCALE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | Test discovery parsed English-only dotnet test output. |
| Fixed in | 71fab58 |
| Defect status | fixed |
| Related | S10-006 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `test_discover` | `{"projectName": "${fx.testsProject}"}` | tests found |

**Expected result**: Discovery works with a non-English Windows display language.

**Independent oracle**: dotnet test --list-tests.

### REG-023 — Native discovery with no cases

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-TESTS |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | Test discovery with no cases reported 'completed'. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S10-002 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | prepare a separate copy of the fixtures in <evidence folder>/unbuilt and never build it. Close the current solution in the owned VS and open <evidence folder>/unbuilt/fixtures/QaFull.slnx; wait for the solution load |
| 2 | `test_discover` | `{"projectName": "${fx.testsProject}", "backend": "test-explorer"}` | success with outcome noTests (not completed), no cases, and the message names the project and says to build it with build_project, then retry |
| 3 | `build_project` | `{"projectName": "${fx.testsProject}", "waitForBuildToFinish": true}` | succeeded |
| 4 | fixture action | — | call test_discover (backend test-explorer) again until it returns cases, at most 60 s: IDE discovery can lag the build |
| 5 | `test_discover` | `{"projectName": "${fx.testsProject}", "backend": "test-explorer"}` | outcome completed; cases for all 5 test methods (including ${fx.testName}), each with a testId and fullyQualifiedName |
| 6 | fixture action | — | close the unbuilt copy and reopen the run's normal QaFull.slnx |

**Expected result**: Native discovery with no cases says so and how to recover, instead of reporting completed; after a build it finds the cases.

**Independent oracle**: Response outcome and message.
