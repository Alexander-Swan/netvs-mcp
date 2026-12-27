# Data tests

Integrity of data the product stores, pages, exports or rewrites: retention, cursors, JSONL files, dumps, encodings, project files, counters.

These documents define the cases. The C# tests in [QA/E2E/NetVsMcp.E2E.Tests](../E2E/NetVsMcp.E2E.Tests/README.md) carry them out. Run order, evidence and rules: [../RUNBOOK.md](../RUNBOOK.md). Fixtures and placeholders: [../FIXTURES.md](../FIXTURES.md).

| Suite | Feature | Cases | P0 | Document |
|---|---|---:|---:|---|
| S03 | Status, events, logs and analytics | 3 | 1 | [S03-status-events-logs-and-analytics.md](S03-status-events-logs-and-analytics.md) |
| S04 | Solution and projects | 1 | 0 | [S04-solution-and-projects.md](S04-solution-and-projects.md) |
| S05 | Documents and navigation | 1 | 0 | [S05-documents-and-navigation.md](S05-documents-and-navigation.md) |
| S06 | Editing and refactoring | 2 | 0 | [S06-editing-and-refactoring.md](S06-editing-and-refactoring.md) |
| S07 | Build, diagnostics and output | 1 | 0 | [S07-build-diagnostics-and-output.md](S07-build-diagnostics-and-output.md) |
| S10 | Tests and coverage | 1 | 0 | [S10-tests-and-coverage.md](S10-tests-and-coverage.md) |
| S12 | Debug inspection and mutation | 1 | 0 | [S12-debug-inspection-and-mutation.md](S12-debug-inspection-and-mutation.md) |
| S14 | Tracepoints | 25 | 4 | [S14-tracepoints.md](S14-tracepoints.md) |
| S22 | Reliability, handoff and soak | 1 | 0 | [S22-reliability-handoff-and-soak.md](S22-reliability-handoff-and-soak.md) |

Total: 36 cases.
