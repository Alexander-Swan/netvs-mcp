# S07 Build, diagnostics and output — functional cases

Builds, cancel/status, error list, document diagnostics, output panes.

21 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S07-001](#s07-001--waited-solution-build-returns-its-own-summary) | Waited solution build returns its own summary | P0 | positive | FX-CONSOLE |
| [S07-002](#s07-002--build-with-an-earlier-summary-still-in-the-pane) | Build with an earlier summary still in the pane | P0 | state | FX-CONSOLE |
| [S07-003](#s07-003--rebuild-clean-and-status) | Rebuild, clean and status | P1 | positive | FX-CONSOLE |
| [S07-004](#s07-004--non-waited-build-and-cancel) | Non-waited build and cancel | P1 | positive | FX-FULL |
| [S07-005](#s07-005--errors-and-warnings-from-an-intentional-diagnostic) | Errors and warnings from an intentional diagnostic | P0 | positive | FX-CONSOLE |
| [S07-006](#s07-006--output-panes-list-write-read-clear) | Output panes: list, write, read, clear | P0 | positive | FX-CONSOLE |
| [S07-007](#s07-007--unknown-pane-names) | Unknown pane names | P1 | negative | FX-CONSOLE |
| [S07-008](#s07-008--binding-diagnostics-for-a-wpf-target) | Binding diagnostics for a WPF target | P1 | positive | FX-WPF |
| [S07-009](#s07-009--vb-build-diagnostics) | VB build diagnostics | P1 | positive | FX-VB |
| [S07-C001](#s07-c001--automation-event-correlated-build-retains-completion-identity) | Automation: event-correlated build retains completion identity | P0 | positive | FX-CONTRACTS |
| [S07-C002](#s07-c002--automation-nonwaiting-build-is-observed-through-build-status-without-replay) | Automation: nonwaiting build is observed through build status without replay | P0 | positive | FX-CONTRACTS |
| [S07-C003](#s07-c003--automation-compiler-diagnostics-page-exact-unsaved-versions) | Automation: compiler diagnostics page exact unsaved versions | P0 | positive | FX-CONTRACTS |
| [S07-C004](#s07-c004--current-contracts-build-owned-diagnostics) | Current contracts: build-owned diagnostics | P0 | positive | FX-CONTRACTS |
| [S07-C005](#s07-c005--documents-diagnostics-filter-the-document-before-limiting-results) | Documents: diagnostics filter the document before limiting results | P0 | positive | FX-CONTRACTS |
| [S07-C006](#s07-c006--build-nothing-to-build-after-a-failed-build-is-no-failure) | Build: nothing to build after a failed build is no failure | P1 | positive | FX-CONTRACTS |
| [S07-C007](#s07-c007--start-a-program-its-configuration-does-not-build-is-not-built) | Start: a program its configuration does not build is not built | P1 | positive | FX-CONTRACTS |
| [S07-C008](#s07-c008--build-a-cancellation-that-comes-too-late-does-not-turn-a-success-into-canceled) | Build: a cancellation that comes too late does not turn a success into canceled | P1 | positive | FX-CONTRACTS |
| [S07-C009](#s07-c009--build-canceling-a-rebuild-while-it-cleans-also-stops-its-build) | Build: canceling a rebuild while it cleans also stops its build | P1 | positive | FX-CONTRACTS |
| [S07-C010](#s07-c010--start-a-canceled-build-is-not-reported-as-a-failed-one) | Start: a canceled build is not reported as a failed one | P1 | positive | FX-CONTRACTS |
| [S07-C011](#s07-c011--build-a-project-is-built-for-the-active-platform) | Build: a project is built for the active platform | P1 | positive | FX-CONTRACTS |
| [S07-C012](#s07-c012--build-a-slow-restore-is-part-of-the-build-not-its-end) | Build: a slow restore is part of the build, not its end | P1 | positive | FX-CONTRACTS |
| [S07-C013](#s07-c013--build-every-framework-of-a-project-is-built-and-an-error-in-one-is-reported) | Build: every framework of a project is built, and an error in one is reported | P1 | positive | FX-CONTRACTS |

### S07-001 — Waited solution build returns its own summary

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
| 1 | `output_clear` | `{"paneName": "Build"}` | — |
| 2 | `build_solution` | `{"waitForBuildToFinish": true}` | completed with errors=0 |
| 3 | `output_read` | `{"paneName": "Build"}` | contains this build's ========== summary |

**Expected result**: The read right after a waited build contains the full summary of that build.

**Independent oracle**: Summary line and timestamp.

### S07-002 — Build with an earlier summary still in the pane

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Review gate | build-output-wait |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_solution` | `{"waitForBuildToFinish": true}` | — |
| 2 | `build_project` | `{"projectName": "${fx.consoleProject}", "waitForBuildToFinish": true}` | completed |
| 3 | `output_read` | `{"paneName": "Build"}` | this build's own summary only: VS clears the Build pane when a build starts, so the earlier summary is gone |

**Expected result**: Unchanged earlier output never satisfies the wait.

### S07-003 — Rebuild, clean and status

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
| 1 | `rebuild_solution` | `{"waitForBuildToFinish": true}` | completed |
| 2 | `clean_solution` | — | cleaned |
| 3 | `build_status` | — | idle with last result |

**Expected result**: Outputs removed by clean and recreated by rebuild.

**Independent oracle**: bin/obj timestamps.

### S07-004 — Non-waited build and cancel

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-FULL |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `build_solution` | `{"waitForBuildToFinish": false}` | accepted — capture: buildId |
| 2 | `build_status` | — | running |
| 3 | `build_cancel` | — | canceled |
| 4 | `build_status` | — | canceled/idle |
| 5 | `build_cancel` | — | nothing to cancel is reported as success |

**Expected result**: Cancel stops only this session's build.

### S07-005 — Errors and warnings from an intentional diagnostic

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
| 1 | `document_write` | `{"path": "${fx.diagFile}", "text": "class D { void M() { int x = \"s\"; } }", "saveAfterWrite": true}` | — |
| 2 | `build_and_get_errors` | `{"includeWarnings": true, "maxItems": 50}` | CS0029 at the exact line |
| 3 | `errors_list` | `{"includeWarnings": true}` | same diagnostic |
| 4 | `diagnostics_for_document` | `{"documentPath": "${fx.diagFile}"}` | same diagnostic |
| 5 | `document_diagnostics` | `{"path": "${fx.diagFile}", "includeWarnings": true}` | same diagnostic with text version |

**Expected result**: All diagnostic tools agree on code, file and line.

**Independent oracle**: dotnet build output.

**Cleanup**: Restore the file. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S07-006 — Output panes: list, write, read, clear

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Review gate | output-write-sync |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_list_panes` | — | Build and Debug present (VS creates General only when something writes to it) |
| 2 | `output_write` | `{"paneName": "QA Pane", "text": "MARKER-1"}` | created and visible |
| 3 | `output_write` | `{"paneName": "QA Pane", "text": "MARKER-1"}` | repeated identical write visible as a second append |
| 4 | `output_write` | `{"paneName": "QA Pane", "text": "   "}` | whitespace-only write |
| 5 | `output_read` | `{"paneName": "QA Pane"}` | MARKER-1MARKER-1    |
| 6 | `output_clear` | `{"paneName": "QA Pane"}` | cleared |

**Expected result**: Reads reflect each write immediately, including identical writes without newline.

### S07-007 — Unknown pane names

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `output_read` | `{"paneName": "No Such Pane"}` | error listing available panes |
| 2 | `output_clear` | `{"paneName": "No Such Pane"}` | error listing available panes |

**Expected result**: Unknown panes are rejected, never read as empty.

### S07-008 — Binding diagnostics for a WPF target

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "QaWpf"}` | startup project set |
| 2 | `debug_start` | — | running: QaWpf under the debugger (binding failures are traced to VS's Debug output only then) |
| 3 | fixture action | — | wait for a new `ready` record in QaWpf/oracle-wpf-<pid>.jsonl (the window and its bindings are created) |
| 4 | `diagnostics_binding_errors` | `{"target": "${fx.wpfProcess}", "timeoutMilliseconds": 5000}` | a binding diagnostic for path `DoesNotExist` (the fixture's one deliberately broken binding, a TextBlock.Text binding); no other binding error |
| 5 | `debug_stop` | — | design mode; QaWpf ends |

**Expected result**: The intentional binding error is reported with its path while the app is debugged.

**Independent oracle**: QaWpf source: exactly one broken binding, Binding("DoesNotExist").

**Cleanup**: Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S07-009 — VB build diagnostics

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-VB |
| Languages / cultures | vb |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `document_write` | `{"path": "${fx.vbDiagFile}", "saveAfterWrite": true, "text": "' Scratch file: S07-009 writes a VB compile error (BC30311) here and restores this content afterwards.\nFriend Module VbDiag\n    Sub Bad()\n        Dim value As Integer = New System.Text.StringBuilder() ' QA:BC30311\n    End Sub\nEnd Module\n"}` | written (the scratch file now has a known conversion error on line 4) |
| 2 | `build_and_get_errors` | — | build failed; exactly one error: BC30311 "Value of type 'StringBuilder' cannot be converted to 'Integer'" in ${fx.vbDiagFile} at line 4, column 32 (verified offline with dotnet build) |
| 3 | `document_write` | `{"path": "${fx.vbDiagFile}", "saveAfterWrite": true, "text": "' Scratch file: S07-009 writes a VB compile error (BC30311) here and restores this content afterwards.\nFriend Module VbDiag\nEnd Module\n"}` | restored |
| 4 | `build_and_get_errors` | — | build succeeded; no errors |

**Expected result**: VB diagnostics are reported like C#, with code, file and position.

**Independent oracle**: dotnet build of the same text.

**Cleanup**: Restore VbDiag.vb to its bound SHA-256 if a step failed. Restore files (even after a failure): document_close(path, policy=Discard, allowDirtyDiscard=true) for every document the case touched; the suite then restores every fixture file, and opens the solution again if a project or solution file changed.

### S07-C001 — Automation: event-correlated build retains completion identity

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S07_Builds/BuildSummaryContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildSummaryContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Build did not complete successfully.
- Build identity is missing.
- Build completion event does not match the result.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S07-C002 — Automation: nonwaiting build is observed through build status without replay

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S07_Builds/BuildSummaryContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildSummaryContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Build acceptance omitted identity.
- Status changed the original build identity.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S07-C003 — Automation: compiler diagnostics page exact unsaved versions

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S07_Builds/BuildDiagnosticsContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildDiagnosticsContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Compiler diagnostic version or paging is incorrect.
- Diagnostic pages changed source version or page boundaries.
- Stale-version rejection did not identify the changed text.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S07-C004 — Current contracts: build-owned diagnostics

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S07_Builds/BuildDiagnosticsContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildDiagnosticsContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Controlled invalid build did not fail.
- Build diagnostics missing.
- Second build diagnostics missing.
- Second build included a diagnostic from the first build.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S07-C005 — Documents: diagnostics filter the document before limiting results

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S07_Builds/BuildDiagnosticsContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildDiagnosticsContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Limited result contains another document or a warning.
- Relative document path was not resolved.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S07-C006 — Build: nothing to build after a failed build is no failure

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_and_get_errors`, `build_configuration_set`, `build_solution`, `solution_open` |
| Execution | auto |
| C# test | [S07_Builds/NothingToBuildContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/NothingToBuildContractTests.cs) |

**Procedure**

1. Make a build fail.
2. Switch to a configuration that builds nothing, and build.

**Expected result**: The build is `completed` with no failed project. It does not repeat the earlier failure.

### S07-C007 — Start: a program its configuration does not build is not built

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_configuration_set`, `build_solution`, `debug_start`, `debug_stop`, `solution_open` |
| Execution | auto |
| C# test | [S07_Builds/NothingToBuildContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/NothingToBuildContractTests.cs) |

**Procedure**

1. Build the program, then break its code and make a build fail.
2. Switch to a configuration that does not build it, and start debugging.

**Expected result**: The program of the last good build starts.

### S07-C008 — Build: a cancellation that comes too late does not turn a success into canceled

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_cancel`, `build_solution`, `build_status`, `output_read` |
| Execution | auto |
| C# test | [S07_Builds/BuildCancelContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildCancelContractTests.cs) |

**Procedure**

1. Build a slow project and cancel at the very end of the build. Do this 14 times, 2 ms later each time.

**Expected result**: Every cancellation call works. A build that Visual Studio finished is never reported as `canceled`.

### S07-C009 — Build: canceling a rebuild while it cleans also stops its build

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_cancel`, `build_status`, `rebuild_solution` |
| Execution | auto |
| C# test | [S07_Builds/BuildCancelContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildCancelContractTests.cs) |

**Procedure**

1. Rebuild a project whose clean takes several seconds.
2. Cancel while it cleans.

**Expected result**: The rebuild ends as `canceled`, and the project is not built.

### S07-C010 — Start: a canceled build is not reported as a failed one

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_cancel`, `build_status`, `debug_start`, `startup_project_set` |
| Execution | auto |
| C# test | [S07_Builds/BuildCancelContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildCancelContractTests.cs) |

**Procedure**

1. Start debugging a project whose build takes several seconds.
2. Cancel the build.

**Expected result**: The start fails, and the reply does not call it a failed build.

### S07-C011 — Build: a project is built for the active platform

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_configuration_set`, `build_project`, `solution_open` |
| Execution | auto |
| C# test | [S07_Builds/BuildScopeContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildScopeContractTests.cs) |

**Procedure**

1. Open a solution with the platforms Any CPU and x64.
2. Build the project with x64, Any CPU and x64 active.

**Expected result**: The project is built for the active platform each time, as its own build log shows.

### S07-C012 — Build: a slow restore is part of the build, not its end

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_cancel`, `build_solution`, `build_status`, `solution_open` |
| Execution | auto |
| C# test | [S07_Builds/BuildScopeContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildScopeContractTests.cs) |

**Procedure**

1. Open a project whose package source answers only after 12 seconds.
2. Start a build during the restore, watch it for 8 seconds, then cancel it.

**Expected result**: The build stays `accepted` or `running` under its own ID while the restore runs, and ends as `canceled`.

### S07-C013 — Build: every framework of a project is built, and an error in one is reported

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `build_and_get_errors`, `build_project`, `project_info`, `solution_open` |
| Execution | auto |
| C# test | [S07_Builds/BuildScopeContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S07_Builds/BuildScopeContractTests.cs) |

**Procedure**

1. Open a solution whose project targets `net10.0` and `net472`, with an error in code that only .NET Framework compiles.
2. Read the project, and build it with `build_and_get_errors`.
3. Correct the error and build the project.

**Expected result**: The project names both frameworks. The build fails with the error and its line. The second build succeeds and makes a library for each framework.
