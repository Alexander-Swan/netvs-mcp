# S13 Breakpoints and dependencies — functional cases

Breakpoint set/list/enable/remove, groups, hit counts, conditions, dependencies.

19 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S13-001](#s13-001--set-list-disable-enable-remove) | Set, list, disable, enable, remove | P0 | positive | FX-CONSOLE |
| [S13-002](#s13-002--condition-and-hit-count) | Condition and hit count | P0 | positive | FX-CONSOLE |
| [S13-003](#s13-003--breakpoint-groups) | Breakpoint groups | P1 | positive | FX-CONSOLE |
| [S13-004](#s13-004--ambiguous-name-is-rejected) | Ambiguous name is rejected | P0 | state | FX-PATHS |
| [S13-005](#s13-005--invalid-locations-and-paths) | Invalid locations and paths | P0 | negative | FX-CONSOLE |
| [S13-006](#s13-006--dependencies-and-diagnostics) | Dependencies and diagnostics | P1 | positive | FX-CONSOLE |
| [S13-007](#s13-007--disable-with-continueexecution-and-settle) | Disable with continueExecution and settle | P1 | positive | FX-CONSOLE |
| [S13-C001](#s13-c001--breakpoints-design-time-state-does-not-claim-enabled-breakpoints-are-bound) | Breakpoints: design-time state does not claim enabled breakpoints are bound | P0 | positive | FX-CONTRACTS |
| [S13-C002](#s13-c002--breakpoints-loaded-source-binds-while-disabled-and-missing-symbol-roots-remain-distinct) | Breakpoints: loaded source binds while disabled and missing-symbol roots remain distinct | P0 | positive | FX-CONTRACTS |
| [S13-C003](#s13-c003--breakpoints-engine-warning-evidence-is-available-without-claiming-current-root-correlation) | Breakpoints: engine warning evidence is available without claiming current root correlation | P0 | positive | FX-CONTRACTS |
| [S13-C004](#s13-c004--breakpoints-running-inspection-preserves-execution-and-caller-breakpoints) | Breakpoints: running inspection preserves execution and caller breakpoints | P0 | positive | FX-CONTRACTS |
| [S13-C005](#s13-c005--debugger-group-mutations-preserve-colocated-caller-breakpoints) | Debugger: group mutations preserve colocated caller breakpoints | P0 | positive | FX-CONTRACTS |
| [S13-C006](#s13-c006--breakpoints-another-hit-count-makes-another-breakpoint) | Breakpoints: another hit count makes another breakpoint | P1 | positive | FX-CONTRACTS |
| [S13-C007](#s13-c007--breakpoints-a-dependent-one-needs-a-statement-of-its-own) | Breakpoints: a dependent one needs a statement of its own | P1 | positive | FX-CONTRACTS |
| [S13-C008](#s13-c008--breakpoints-one-at-a-later-statement-does-not-block-the-line) | Breakpoints: one at a later statement does not block the line | P1 | positive | FX-CONTRACTS |
| [S13-C009](#s13-c009--breakpoints-a-refused-ambiguous-name-tells-how-to-remove-one-of-them) | Breakpoints: a refused ambiguous name tells how to remove one of them | P2 | positive | FX-CONTRACTS |
| [S13-C010](#s13-c010--breakpoints-the-list-has-the-hit-count-the-user-set-in-visual-studio) | Breakpoints: the list has the hit count the user set in Visual Studio | P1 | positive | FX-CONTRACTS |
| [S13-C011](#s13-c011--breakpoints-a-dependency-that-cannot-be-read-says-why) | Breakpoints: a dependency that cannot be read says why | P1 | state | FX-CONTRACTS |
| [S13-C012](#s13-c012--breakpoints-a-point-merged-with-a-prerequisite-is-refused) | Breakpoints: a point merged with a prerequisite is refused | P1 | negative | FX-CONTRACTS |
| [S13-C013](#s13-c013--breakpoints-one-is-enabled-and-disabled-by-its-file-and-line) | Breakpoints: one is enabled and disabled by its file and line | P1 | positive | FX-CONTRACTS |
| [S13-C014](#s13-c014--breakpoints-disabling-a-group-can-let-the-program-go-on) | Breakpoints: disabling a group can let the program go on | P1 | positive | FX-CONTRACTS |

### S13-001 — Set, list, disable, enable, remove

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
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound — capture: name |
| 2 | `breakpoint_list` | — | contains name and group |
| 3 | `breakpoint_enable` | `{"name": "${name}", "enabled": false}` | disabled |
| 4 | `breakpoint_enable` | `{"name": "${name}", "enabled": true}` | enabled |
| 5 | `breakpoint_remove` | `{"name": "${name}"}` | removed |

**Expected result**: List reflects every change; a disabled breakpoint never stops.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location.

### S13-002 — Condition and hit count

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
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "condition": "i == 3", "groupName": "${case.group}"}` | bound |
| 3 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine2}", "hitCount": 5, "hitCountType": "equals", "groupName": "${case.group}"}` | bound |
| 4 | `breakpoint_list` | — | the first has condition `i == 3` and no hitCount/hitCountType; the second has hitCount 5, hitCountType equals |
| 5 | `debug_start` | — | running |
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the FIRST stop is at debugLine; nothing stopped for i = 0..2 — capture: stopId, generation |
| 7 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 3: the condition filtered iterations 0..2 |
| 8 | `debug_continue` | — | running |
| 9 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the next stop is at debugLine2 (its 5th hit) — capture: stopId, generation |
| 10 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 4: debugLine2's fifth hit, iterations 0..3 passed without a stop |
| 11 | `debug_continue` | — | running |
| 12 | `debug_wait_for_break` | `{"timeoutSeconds": 15}` | no further stop: the program runs i = 5..19 and exits (a timeout or an ended session, never a stop) |
| 13 | fixture action | — | ${fx.consoleOracle} has its `end` record with 20 visit records (i = 0..19): no iteration was skipped while filtering |
| 14 | `debug_get_mode` | — | design mode: the program ended |

**Expected result**: Exactly two stops: debugLine at i = 3 and debugLine2 at i = 4 (its 5th hit); none before, between or after.

**Independent oracle**: QaConsole oracle (visit records i = 0..19) and the evaluated i at each stop.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S13-003 — Breakpoint groups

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
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "qa-grp-s13003"}` | bound |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine2}", "groupName": "qa-grp-s13003"}` | bound |
| 3 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.hotLine}", "groupName": "qa-ctl-s13003"}` | bound (control group) |
| 4 | `breakpoint_group_list` | `{"groupName": "qa-grp-s13003"}` | exactly 2 points (debugLine, debugLine2), both enabled |
| 5 | `breakpoint_group_list` | `{"groupName": "qa-ctl-s13003"}` | exactly 1 point (hotLine), enabled |
| 6 | `breakpoint_group_enable` | `{"groupName": "QA-GRP-S13003", "enabled": false}` | matched 2, updated 2: the casing variant selects the group (ordinal, case-insensitive) |
| 7 | `breakpoint_group_list` | `{"groupName": "qa-grp-s13003"}` | both disabled |
| 8 | `breakpoint_group_list` | `{"groupName": "qa-ctl-s13003"}` | still 1 point, still enabled: the control group is untouched |
| 9 | `breakpoint_group_remove` | `{"groupName": "Qa-Grp-S13003"}` | matched 2: both test points removed through another casing |
| 10 | `breakpoint_list` | — | no point at debugLine or debugLine2; the control point at hotLine is still there and enabled |
| 11 | `breakpoint_group_remove` | `{"groupName": "qa-ctl-s13003"}` | matched 1: the control point removed |

**Expected result**: Group operations act on exactly the group's members, in any casing, and never on another group.

**Independent oracle**: breakpoint_group_list and breakpoint_list before and after each operation.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=qa-grp-s13003) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=qa-ctl-s13003) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location.

### S13-004 — Ambiguous name is rejected

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-PATHS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `breakpoint_set` | `{"documentPath": "${fx.sharedA}", "line": "${fx.sharedLine}", "groupName": "${case.group}"}` | bound; save its VS-generated name as ${sharedName} — capture: sharedName, sharedName=$ |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.sharedB}", "line": "${fx.sharedLine}", "groupName": "${case.group}"}` | bound in the other Shared.cs; its VS-generated name equals ${sharedName} (same file name, line and column) |
| 3 | `breakpoint_remove` | `{"name": "${sharedName}"}` | rejected: the name matches two breakpoints |
| 4 | `breakpoint_enable` | `{"name": "${sharedName}", "enabled": false}` | rejected, nothing changed |
| 5 | `breakpoint_list` | — | both points still listed and enabled, one per Shared.cs |
| 6 | `breakpoint_group_remove` | `{"groupName": "${case.group}"}` | both removed through the case's group |

**Expected result**: Name ambiguity never acts on several points.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location.

### S13-005 — Invalid locations and paths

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
| 1 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": 999999, "groupName": "${case.group}"}` | request error naming the location |
| 2 | `breakpoint_set` | `{"documentPath": "Missing.cs", "line": 1, "groupName": "${case.group}"}` | request error |
| 3 | `tracepoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "message": "x", "filePath": "Z:/no/such/dir/t.jsonl", "groupName": "${case.group}"}` | filePath not usable |

**Expected result**: No orphan breakpoint after a failure.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Clear the case's retained tracepoint records (removing points keeps them), per session: tracepoint_data_clear(groupName=${case.group}) then tracepoint_data(groupName=${case.group}) returns 0 records [the fixture's session]. Delete any trace file the case wrote under ${run.root}.

### S13-006 — Dependencies and diagnostics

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
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "condition": "i == 3 \|\| i == 5", "groupName": "${case.group}"}` | the stopping prerequisite, bound; save its name as ${prereq} — capture: prereq, prereq=$ |
| 3 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine2}", "dependsOnBreakpointName": "${prereq}", "groupName": "${case.group}"}` | the dependent, bound |
| 4 | `breakpoint_list` | — | the dependent reports dependsOnBreakpointName ${prereq}, dependencyEnforced true and no dependencyError |
| 5 | `debug_start` | — | running |
| 6 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the FIRST stop is the prerequisite at debugLine: the dependent at debugLine2 did not stop in iterations 0..2, although it is unconditional — capture: stopId, generation |
| 7 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 3 |
| 8 | `debug_continue` | — | running |
| 9 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the dependent stops at debugLine2 in the same iteration — capture: stopId, generation |
| 10 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 3: the dependent was enabled by the prerequisite's hit |
| 11 | `breakpoint_list` | — | after the trigger: the dependent is still enforced, with no dependencyError |
| 12 | `debug_continue` | — | running |
| 13 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the prerequisite stops again at i=5; no dependent stop occurred at i=4 — capture: stopId, generation |
| 14 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 5: another prerequisite hit rearms the native dependency |
| 15 | `debug_continue` | — | running |
| 16 | `debug_wait_for_break` | `{"timeoutSeconds": 30}` | the rearmed dependent stops at debugLine2 at i=5 — capture: stopId, generation |
| 17 | `debug_evaluate` | `{"expression": "i", "expectedStopId": "${stopId}", "expectedGeneration": "${generation}"}` | 5: the dependent fires after the second prerequisite hit |
| 18 | `debug_stop` | — | design mode |
| 19 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.hotLine}", "dependsOnBreakpointName": "NoSuchBreakpoint-s13006", "groupName": "${case.group}"}` | rejected: the prerequisite name must identify exactly one breakpoint |
| 20 | `breakpoint_list` | — | no point at hotLine: the rejected dependent left nothing behind |

**Expected result**: The dependent never fires before its prerequisite is hit, fires in the triggering iteration, and rearms on the next prerequisite hit (i=5).

**Independent oracle**: Evaluated i at each stop against the QaConsole loop (debugLine precedes debugLine2 in every iteration).

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S13-007 — Disable with continueExecution and settle

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Preconditions**

- Paused in Main at debugLine of QaConsole (i = 0), set up by the case's first steps.

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `startup_project_set` | `{"projectName": "${fx.consoleProject}"}` | startup project set |
| 2 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine}", "groupName": "${case.group}"}` | bound — capture: name |
| 3 | `debug_start` | — | running |
| 4 | `debug_wait_for_break` | `{"timeoutSeconds": 60}` | stopped at debugLine in Main (i = 0) — capture: stopId, generation, processId |
| 5 | `breakpoint_set` | `{"documentPath": "${fx.program}", "line": "${fx.debugLine2}", "groupName": "${case.group}-sentinel"}` | a separate owned sentinel immediately after debugLine; it makes the resumed stop deterministic |
| 6 | `breakpoint_enable` | `{"name": "${name}", "enabled": false, "continueExecution": true, "settleTimeoutMilliseconds": 2000}` | disabled; continuation is requested while disabling (the documented contract); the response reports the observed resume outcome |
| 7 | `debug_status` | — | paused at debugLine2 in iteration i = 0 with a stopId different from the setup's: the sentinel proves execution advanced — capture: resumedStopId=stopId |
| 8 | `breakpoint_enable` | `{"name": "${name}", "enabled": true}` | enabled without requesting another resume |
| 9 | `breakpoint_list` | — | the case's point is enabled again; unrelated points are unchanged |
| 10 | `debug_status` | — | still at the sentinel pause with the same post-resume stopId: enabling did not resume again |
| 11 | `debug_stop` | — | design mode |

**Expected result**: Disabling with continueExecution resumes the program; enabling restores the point without an implicit execution command.

**Cleanup**: Remove the case's own points, per session: breakpoint_group_remove(groupName=${case.group}) then breakpoint_list shows none of its points [the fixture's session]; breakpoint_group_remove(groupName=${case.group}-sentinel) then breakpoint_list shows none of its points [the fixture's session]. Never remove points by location. Restore the startup project recorded with startup_project_get before the case, in the fixture's session. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S13-C001 — Breakpoints: design-time state does not claim enabled breakpoints are bound

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S13_Breakpoints/BindingTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/BindingTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Design-time binding or page boundaries were misreported.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S13-C002 — Breakpoints: loaded source binds while disabled and missing-symbol roots remain distinct

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S13_Breakpoints/BindingTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/BindingTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- The loaded source has no observed bound child location.
- Disabled state was hidden by a binding claim.
- A missing-symbol breakpoint was falsely reported bound.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S13-C003 — Breakpoints: engine warning evidence is available without claiming current root correlation

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S13_Breakpoints/BindingTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/BindingTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- No live breakpoint error/warning notification was observed.
- Notification message or generation was lost.
- Engine flag combinations were not normalized with raw flags preserved.
- Historical warnings were not distinguished from current root errors.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S13-C004 — Breakpoints: running inspection preserves execution and caller breakpoints

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S13_Breakpoints/BindingTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/BindingTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Binding inspection paused execution or mutated breakpoints.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S13-C005 — Debugger: group mutations preserve colocated caller breakpoints

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Languages / cultures | csharp |
| Execution | auto |
| C# test | [S13_Breakpoints/BreakpointGroupContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/BreakpointGroupContractTests.cs) |
| Required variants | 1 |

**The test fails for any of these reasons**

- Colocated caller breakpoint was not created independently.
- Disabling an owned group changed the caller breakpoint.
- Owned group removal was not exact.
- Removing an owned group changed the caller breakpoint.

**Expected result**: None of these happens, and cleanup succeeds.

**Independent oracle**: Executable buffer/disk comparisons, source markers and exact stop/frame/process/result identities; see the C# test.

**Cleanup**: The suite always removes its owned points/watches/previews, discards its buffers, restores fixture bytes, verifies design mode and restores the original prepared solution. A cleanup failure fails the case.

### S13-C006 — Breakpoints: another hit count makes another breakpoint

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_list`, `breakpoint_set` |
| Execution | auto |
| C# test | [S13_Breakpoints/SameLineContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/SameLineContractTests.cs) |

**Procedure**

1. Set two breakpoints on one line, for hit 2 and for hit 5.

**Expected result**: Both are created and listed with their hit counts.

### S13-C007 — Breakpoints: a dependent one needs a statement of its own

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_list`, `breakpoint_set` |
| Execution | auto |
| C# test | [S13_Breakpoints/SameLineContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/SameLineContractTests.cs) |

**Procedure**

1. Set a breakpoint on a line, then a dependent one at the same statement, with and without a condition.
2. Set a dependent one at another statement of the line.

**Expected result**: The first two are refused with the reason. The last one is created, so three are listed.

### S13-C008 — Breakpoints: one at a later statement does not block the line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_list`, `breakpoint_set` |
| Execution | auto |
| C# test | [S13_Breakpoints/SameLineContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/SameLineContractTests.cs) |

**Procedure**

1. Set a breakpoint at the second statement of a line.
2. Set one at the start of the line.

**Expected result**: Both are created and listed.

### S13-C009 — Breakpoints: a refused ambiguous name tells how to remove one of them

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P2 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_list`, `breakpoint_remove`, `breakpoint_set` |
| Execution | auto |
| C# test | [S13_Breakpoints/SameLineContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/SameLineContractTests.cs) |

**Procedure**

1. Set two breakpoints on one line without a group, which gives them the same name.
2. Remove one by that name.

**Expected result**: The call is refused, and its advice does not name the group tools.

### S13-C010 — Breakpoints: the list has the hit count the user set in Visual Studio

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp and /mcp-wu |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_list`, `breakpoint_set`, `editor_goto_line`, `execute_command`, `toolwindow_hide`, `ui_click`, `ui_send_keys` |
| Execution | auto |
| C# test | [S13_Breakpoints/SameLineContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/SameLineContractTests.cs) |

**Procedure**

1. Hide the NetVsMcp tool window if it is open, and set a breakpoint for hit 2.
2. Change the hit count to 7 in Visual Studio's own window, with mouse and keyboard.

**Expected result**: `breakpoint_list` shows 7.

### S13-C011 — Breakpoints: a dependency that cannot be read says why

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_list`, `breakpoint_set` |
| Execution | auto |
| C# test | [S13_Breakpoints/SameLineContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/SameLineContractTests.cs) |

**Procedure**

1. Set a breakpoint, and a second one that depends on it.
2. Set another one with a condition on the line of the first. Visual Studio gives both the same name, so the link is no longer unique.

**Expected result**: `breakpoint_list` shows the dependent one with `dependencyEnforced` false, the name it was set with, and the reason in `dependencyError`.

### S13-C012 — Breakpoints: a point merged with a prerequisite is refused

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_list`, `breakpoint_set`, `tracepoint_set` |
| Execution | auto |
| C# test | [S13_Breakpoints/SameLineContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/SameLineContractTests.cs) |

**Procedure**

1. Set a breakpoint, and a second one that depends on it.
2. Set a tracepoint on the line of the first. Visual Studio adds no point and returns the first one.

**Expected result**: The call fails as an invalid request that names the breakpoint already on the line. Nothing is added or changed.

### S13-C013 — Breakpoints: one is enabled and disabled by its file and line

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_enable`, `breakpoint_list`, `breakpoint_set` |
| Execution | auto |
| C# test | [S13_Breakpoints/EnableContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/EnableContractTests.cs) |

**Procedure**

1. Set breakpoints on two lines.
2. Disable and enable one by `documentPath` and `line`, with the absolute path and with the path in the solution.
3. Do the same for a line without a breakpoint, and with a line but no file.

**Expected result**: Only the breakpoint on the named line changes. A line without a breakpoint is reported as not updated, and a line without a file is refused. Neither changes anything.

### S13-C014 — Breakpoints: disabling a group can let the program go on

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONTRACTS |
| Tools | `breakpoint_group_enable`, `breakpoint_list`, `breakpoint_set`, `debug_start`, `debug_status`, `debug_wait_for_break` |
| Execution | auto |
| C# test | [S13_Breakpoints/EnableContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S13_Breakpoints/EnableContractTests.cs) |

**Procedure**

1. Set two breakpoints of one group in a loop, and one of another group after it. Start and stop at the first.
2. Disable the first group with `continueExecution`.
3. Enable it again with `continueExecution`.

**Expected result**: Both points of the group are disabled before the program goes on, so that it stops at the point of the other group, and the reply identifies that stop. Enabling never lets the program go on.
