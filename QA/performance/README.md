# Performance and reliability tests

Throughput, latency, startup, payload scaling, handoff/shutdown recovery and soak.

These documents define the cases. The C# tests in [QA/E2E/NetVsMcp.E2E.Tests](../E2E/NetVsMcp.E2E.Tests/README.md) carry them out. Run order, evidence and rules: [../RUNBOOK.md](../RUNBOOK.md). Fixtures and placeholders: [../FIXTURES.md](../FIXTURES.md).

| Suite | Feature | Cases | P0 | Document |
|---|---|---:|---:|---|
| S14 | Tracepoints | 3 | 0 | [S14-tracepoints.md](S14-tracepoints.md) |
| S21 | Performance | 4 | 0 | [S21-performance.md](S21-performance.md) |
| S22 | Reliability, handoff and soak | 7 | 0 | [S22-reliability-handoff-and-soak.md](S22-reliability-handoff-and-soak.md) |

Total: 14 cases.
