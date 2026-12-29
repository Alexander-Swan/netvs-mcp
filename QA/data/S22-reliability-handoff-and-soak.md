# S22 Reliability, handoff and soak — data cases

Router handoff/shutdown, concurrency, recovery and long-running growth.

1 case. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S22-005](#s22-005--analytics-buffer-drain-retry-full-buffer-rejection) | Analytics buffer: drain, retry, full-buffer rejection | P1 | reliability | FX-MULTI |

### S22-005 — Analytics buffer: drain, retry, full-buffer rejection

| Field | Value |
|---|---|
| Area | Data |
| Priority | P1 |
| Type | reliability |
| Endpoint | /mcp |
| Fixture | FX-MULTI |
| Languages / cultures | csharp |
| Execution | script |

**Procedure**

1. Run the unit tests for retry without duplicates, the bounded buffer, saving everything before a read, a shutdown that does not wait for the disk, and recording during a commit.
2. Let `QA/harness/drivers/NetVsMcp.Analytics.Qa` record 15,000 calls from eight threads after a first one, read them, and end.
3. Count the calls in the database, which must have all 15,001. It is a database of the run's own, never the installed one.

**Expected result**: No call is stored twice, and a read counts every call. A router that stops may lose the calls of its last moment.

**Independent oracle**: The number of calls in the database.
