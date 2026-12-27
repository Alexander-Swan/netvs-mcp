# Extension-hosted router lifecycle tests

This focused specification is part of the QA authority. Execute only through the case selection and ownership/evidence rules in [the runbook](../RUNBOOK.md). Normal close/crash, churn and final shutdown belong to S22-001–S22-004. The manual UI handoff, live-settings/panel recovery and isolated legacy-upgrade scenarios are S22-006–S22-008. Their catalog procedures are generated from the sections below; this file is not a separate qualification result. The VSIX must not start a separate broker executable.

Use only controlled experimental VS instances and throwaway solutions. Identify exact test process IDs before closing or terminating them; leave other VS instances untouched.

## Setup

1. Build and install the Debug VSIX in an experimental profile.
2. Open two or more controlled instances with distinct solutions.
3. Verify one listener on the configured Debug port (default 5051), owned by one test `devenv.exe`.
4. Verify all test sessions appear in NetVsMcp and the status count matches. No matching-channel legacy broker should remain.
5. Keep any Release endpoint isolated on its own port (default 5050).

## Normal close and crash takeover

1. Record the master process and remaining test process IDs.
2. Close the master normally. Verify a surviving test instance acquires the listener and all remaining sessions reconnect.
3. Repeat with forced termination of only the controlled master.
4. Verify one owner, no replacement broker executable, and no replayed mutations. Reconcile state after any interrupted request.

There is no fixed successor ordering during normal election. Do not assert a specific survivor unless explicitly requesting a handoff.

## Explicit handoff

1. In a follower, use the status menu's Make this instance master action.
2. Verify that exact instance becomes listener owner and every VS process remains alive.
3. Verify the action becomes disabled for the new master.
4. Repeat using the management-window header.

## Live settings and panel recovery

1. Change the HTTP port to an unused test port. Verify the new health endpoint and registrations without restarting VS.
2. Verify active hints and manual registration URLs follow the new port.
3. Test log/session directories using temporary locations.
4. Attempt an occupied port or invalid directory; verify validation preserves the running configuration.
5. Exercise startup failure rollback with the automated host fixture.
6. Restore original settings and confirm the old temporary listener is closed.
7. Open the panel during startup or handoff and verify automatic recovery without clicking Refresh.

## Legacy upgrade cleanup

1. In an isolated test environment, create the historical per-user Run entry and start a matching-channel legacy broker.
2. Load the new extension. Verify startup removal and broker exit precede router startup.
3. Verify another user's process, an opposite-channel broker, and unrelated Run entries are preserved.
4. Verify missing historical Release startup targets are removed and repeated cleanup is harmless.

Automated migration tests use a controlled fake broker process to check identity/channel filtering and shutdown without altering installed client configuration.

## Final-instance shutdown

Close all controlled test instances. Verify their listener disappears and no separate broker remains. Check the other channel still works. Clean up temporary settings, files, and processes.
