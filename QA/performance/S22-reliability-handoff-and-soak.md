# S22 Reliability, handoff and soak — performance and reliability cases

Router handoff/shutdown, concurrency, recovery and long-running growth.

10 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S22-001](#s22-001--sequential-and-80-overlapping-master-transfers) | Sequential and 80 overlapping master transfers | P1 | reliability | FX-MULTI |
| [S22-002](#s22-002--quitkill-old-or-successor-master-at-0-500-ms) | Quit/kill old or successor master at 0-500 ms | P1 | reliability | FX-MULTI |
| [S22-003](#s22-003--join-during-churn-and-staggered-exits) | Join during churn and staggered exits | P1 | reliability | FX-MULTI |
| [S22-004](#s22-004--four-hour-soak-5-instances-6-readers) | Four-hour soak, 5 instances, 6 readers | P1 | reliability | FX-MULTI |
| [S22-006](#s22-006--manual-router-handoff-from-status-menu-and-management-header) | Manual router handoff from status menu and management header | P1 | reliability | FX-MULTI |
| [S22-007](#s22-007--live-settings-validation-rollback-and-panel-recovery) | Live settings validation, rollback and panel recovery | P1 | reliability | FX-MULTI |
| [S22-008](#s22-008--isolated-legacy-upgrade-cleanup-preserves-unrelated-configuration) | Isolated legacy upgrade cleanup preserves unrelated configuration | P1 | reliability | FX-MULTI |
| [S22-C001](#s22-c001--handoff-while-the-usage-statistics-cannot-be-saved) | Handoff while the usage statistics cannot be saved | P1 | reliability | FX-MULTI |
| [S22-C002](#s22-c002--registration-goes-on-after-dropped-connections) | Registration goes on after dropped connections | P1 | reliability | FX-MULTI |
| [S22-C003](#s22-c003--several-instances-can-connect-to-the-router-at-once) | Several instances can connect to the router at once | P1 | reliability | FX-MULTI |
| [S22-C004](#s22-c004--a-second-handoff-request-does-not-end-the-next-turn-as-router) | A second handoff request does not end the next turn as router | P1 | reliability | FX-MULTI |

### S22-001 — Sequential and 80 overlapping master transfers

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |
| Channel | The build under test; the installed Release build with `NETVSMCP_E2E_RELEASE=1` |

**Procedure**

1. Start the router driver with several instances under load.
2. Move the router role four times in a row and 80 times overlapping, then lose, crash and add instances. The long form does all of it 20 times.
3. Check that every reply came from the right instance, no outage is longer than 10 seconds, and no registration is lost or doubled.

**Expected result**: No wrong routing, lost state, hangs or growth beyond budgets.

**Independent oracle**: The samples, events and process records of the test itself.

### S22-002 — Quit/kill old or successor master at 0-500 ms

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |
| Channel | The build under test; the installed Release build with `NETVSMCP_E2E_RELEASE=1` |

**Procedure**

1. Move the router role, and close or kill the old or the new router 0 to 500 ms later.
2. Check routing, the length of the outage and the remaining registrations.

**Expected result**: No wrong routing, lost state, hangs or growth beyond budgets.

**Independent oracle**: The samples, events and process records of the test itself.

### S22-003 — Join during churn and staggered exits

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. Using 5 owned instances under 6 readers: join replacement instances during handoff churn, then stagger graceful and forced exits of master and followers.
2. Verify the last owned survivor, the live session count and that pre-existing sessions are untouched.

**Expected result**: No wrong routing, lost state, hangs or growth beyond budgets.

**Independent oracle**: The samples, events and process records of the test itself.

### S22-004 — Four-hour soak, 5 instances, 6 readers

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |
| Channel | Release only, see [release-only tests](../RUNBOOK.md#release-only-tests) |

**Procedure**

1. Read for four hours with 5 instances and 6 clients, with a handoff every minute.
2. Judge the growth of memory and handles of each instance.
3. Check that the log has no busy analytics database, and that the database is intact.

**Expected result**: No wrong routing, lost state, hangs or growth beyond budgets.

**Independent oracle**: The samples, events and process records of the test itself.

### S22-006 — Manual router handoff from status menu and management header

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | manual |
| Related | ../specifications/router-lifecycle.md#explicit-handoff |

**Preconditions**

- Only isolated owned instances and configuration; installing or altering a normal profile requires explicit authorization.

**Procedure**

1. In a follower, use the status menu's Make this instance master action.
2. Verify that exact instance becomes listener owner and every VS process remains alive.
3. Verify the action becomes disabled for the new master.
4. Repeat using the management-window header.

**Expected result**: Every numbered assertion holds and original settings/ownership are restored.

**Independent oracle**: Recorded listener/PID identities, UI screenshots, settings before/after, logs and cleanup receipt.

### S22-007 — Live settings validation, rollback and panel recovery

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | manual |
| Related | ../specifications/router-lifecycle.md#live-settings-and-panel-recovery |

**Preconditions**

- Only isolated owned instances and configuration; installing or altering a normal profile requires explicit authorization.

**Procedure**

1. Change the HTTP port to an unused test port. Verify the new health endpoint and registrations without restarting VS.
2. Verify active hints and manual registration URLs follow the new port.
3. Test log/session directories using temporary locations.
4. Attempt an occupied port or invalid directory; verify validation preserves the running configuration.
5. Exercise startup failure rollback with the automated host fixture.
6. Restore original settings and confirm the old temporary listener is closed.
7. Open the panel during startup or handoff and verify automatic recovery without clicking Refresh.

**Expected result**: Every numbered assertion holds and original settings/ownership are restored.

**Independent oracle**: Recorded listener/PID identities, UI screenshots, settings before/after, logs and cleanup receipt.

### S22-008 — Isolated legacy upgrade cleanup preserves unrelated configuration

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | manual |
| Related | ../specifications/router-lifecycle.md#legacy-upgrade-cleanup |

**Preconditions**

- Only isolated owned instances and configuration; installing or altering a normal profile requires explicit authorization.

**Procedure**

1. In an isolated test environment, create the historical per-user Run entry and start a matching-channel legacy broker.
2. Load the new extension. Verify startup removal and broker exit precede router startup.
3. Verify another user's process, an opposite-channel broker, and unrelated Run entries are preserved.
4. Verify missing historical Release startup targets are removed and repeated cleanup is harmless.
5. Automated migration tests use a controlled fake broker process to check identity/channel filtering and shutdown without altering installed client configuration.

**Expected result**: Every numbered assertion holds and original settings/ownership are restored.

**Independent oracle**: Recorded listener/PID identities, UI screenshots, settings before/after, logs and cleanup receipt.

### S22-C001 — Handoff while the usage statistics cannot be saved

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. Block writes to the database of the usage statistics, and make 20 calls that the router cannot save.
2. Move the router role to the second instance. Check who listens on the port, and that both instances are registered, within 10 seconds.
3. Allow writes again, and check in the database that the 20 calls are counted.

**Expected result**: The role moves within 10 seconds, and no call is lost from the statistics.

**Independent oracle**: The owner of the port in Windows, and the database read without the product.

### S22-C002 — Registration goes on after dropped connections

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. Connect to the registration pipe of the router 1000 times from four threads, and leave at once each time.
2. Ask the router over the same pipe which process it is.
3. Move the router role to the second instance. Check who listens on the port, and that both instances are registered.

**Expected result**: The router still answers on the pipe, and the role moves.

**Independent oracle**: The registration pipe itself, and the owner of the port in Windows.

### S22-C003 — Several instances can connect to the router at once

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. Connect to the registration pipe of the router. Read from Windows how many pipes of this name are open.
2. Ask the router over the same pipe which process it is.

**Expected result**: More than six pipes are open, so six more instances can connect at once, and the router still answers.

**Independent oracle**: The number of open pipes in Windows.

### S22-C004 — A second handoff request does not end the next turn as router

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. Ask the router twice, 100 ms apart, to move the role to the second instance. Check who listens on the port.
2. Move the role back to the main instance. Check who listens on the port, and that both instances are registered.
3. Read the owner of the port for five more seconds.

**Expected result**: The main instance keeps the role after it got it back.

**Independent oracle**: The owner of the port in Windows.
