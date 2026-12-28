# S02 Sessions and routing — functional cases

Session listing/selection, explicit routes, ambiguity, launch and close of owned instances.

9 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S02-001](#s02-001--list-get-and-select-a-session) | List, get and select a session | P0 | positive | FX-CONSOLE |
| [S02-002](#s02-002--explicit-routing-reaches-only-the-named-session) | Explicit routing reaches only the named session | P0 | positive | FX-MULTI |
| [S02-003](#s02-003--ambiguous-missing-and-stale-routes) | Ambiguous, missing and stale routes | P0 | negative | FX-MULTI |
| [S02-004](#s02-004--launch-and-close-an-owned-instance) | Launch and close an owned instance | P0 | positive | FX-NONE |
| [S02-005](#s02-005--close-with-a-wrong-ownership-token) | Close with a wrong ownership token | P0 | negative | FX-CONSOLE |
| [S02-006](#s02-006--pause-and-resume-session-automation) | Pause and resume session automation | P1 | positive | FX-CONSOLE |
| [S02-007](#s02-007--same-name-sessions-in-two-folders) | Same-name sessions in two folders | P1 | positive | FX-MULTI |
| [S02-C001](#s02-c001--automation-pause-blocks-mutation-and-preserves-read-access) | Automation: pause blocks mutation and preserves read access | P0 | positive | FX-CONTRACTS |
| [S02-C002](#s02-c002--routing-follows-a-solution-that-was-closed-or-opened) | Routing follows a solution that was closed or opened | P1 | state | FX-CONTRACTS |

### S02-001 — List, get and select a session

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
| 1 | `vs_list_sessions` | — | owned fixture session with solution path and PID |
| 2 | `vs_get_session` | `{"sessionId": "${run.sessionId}"}` | same session when routed explicitly |
| 3 | `vs_select_session` | `{"sessionId": "${run.sessionId}"}` | selection acknowledged |

**Expected result**: Session data identifies the owned fixture by PID and solution path.

**Independent oracle**: Compare with the OS process list.

### S02-002 — Explicit routing reaches only the named session

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `solution_info` | `{"sessionId": "${run.sessionA}"}` | session A's solution (copy a) |
| 2 | `solution_info` | `{"sessionId": "${run.sessionB}"}` | session B's solution (copy b) |
| 3 | `find_in_files` | `{"query": "qa-multi-marker", "sessionId": "${run.sessionB}"}` | only session B's marker |
| 4 | `find_in_files` | `{"query": "qa-multi-marker", "sessionId": "${run.sessionA}"}` | only session A's marker |

**Expected result**: Every call lands on the session named by its route.

**Independent oracle**: Unique marker file contents per fixture copy.

### S02-003 — Ambiguous, missing and stale routes

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `solution_info` | — | documented implicit routing may select the active session; verify its identity against vs_list_sessions; if no unique default exists, ambiguity must list candidates |
| 2 | `solution_info` | `{"sessionId": "does-not-exist"}` | unknown session error |
| 3 | `solution_info` | `{"solutionName": "${fx.duplicateName}"}` | ambiguous duplicate name rejected, listing both candidates |

**Expected result**: Explicit missing and ambiguous routes never fall back; implicit routing follows the documented active-session default.

### S02-004 — Launch and close an owned instance

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-NONE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_launch_instance` | `{"experimental": true, "timeoutSeconds": 180}` | returns the owned sessionId as a string — capture: ownedLaunchSessionId |
| 2 | `vs_list_sessions` | — | new session registered; the owned test session is still there |
| 3 | `vs_close_instance` | `{"sessionId": "${ownedLaunchSessionId}", "timeoutSeconds": 60}` | exitObserved true; only the launched instance exits |
| 4 | `vs_list_sessions` | — | the launched session is gone; the owned test session remains |

**Expected result**: Only the launched instance closes; pre-existing sessions stay.

**Independent oracle**: OS process list before/after.

**Cleanup**: Verify no owned devenv remains.

### S02-005 — Close with a wrong ownership token

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_close_instance` | `{"ownershipToken": "not-a-token"}` | rejected |
| 2 | `vs_list_sessions` | — | the owned test session is still registered |

**Expected result**: A foreign or invalid token never closes VS.

### S02-006 — Pause and resume session automation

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
| 1 | `session_automation_control` | `{"paused": true}` | paused |
| 2 | `solution_info` | — | documented paused behavior: reads still work while automation is paused |
| 3 | `startup_project_set` | `{"projectName": "QaConsole"}` | documented paused behavior: a mutation is refused while paused |
| 4 | `session_automation_control` | `{"paused": false}` | resumed |
| 5 | `startup_project_set` | `{"projectName": "QaConsole"}` | mutations work again |

**Expected result**: Pausing blocks or flags automation as documented and resuming restores it.

**Cleanup**: Resume automation. Restore the startup project recorded with startup_project_get before the case, in the fixture's session.

### S02-007 — Same-name sessions in two folders

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `vs_list_sessions` | — | both listed with distinct paths |
| 2 | `solution_info` | `{"solutionPath": "${fx.second.solutionPath}"}` | second solution |

**Expected result**: Routing by full path disambiguates same-name solutions.

### S02-C001 — Automation: pause blocks mutation and preserves read access

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S02_Sessions/SessionLifecycleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S02_Sessions/SessionLifecycleContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Paused session accepted a mutation.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S02-C002 — Routing follows a solution that was closed or opened

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `solution_close`, `solution_info`, `solution_open` |
| Execution | auto |
| C# test | [S02_Sessions/SessionLifecycleContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S02_Sessions/SessionLifecycleContractTests.cs) |

**Procedure**

1. Close the solution, and call `solution_info` with its path at once.
2. Open the solution, and call `solution_info` with its path at once. Repeat 5 times.

**Expected result**: The closed solution finds no session; the opened one finds it on the first call.
