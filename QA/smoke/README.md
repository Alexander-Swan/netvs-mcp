# Smoke tests

Fast go/no-go check of a candidate: one short case per feature, about 15 minutes. Run first on every build; any failure stops the run.

These documents define the cases. The C# tests in [QA/E2E/NetVsMcp.E2E.Tests](../E2E/NetVsMcp.E2E.Tests/README.md) carry them out. Run order, evidence and rules: [../RUNBOOK.md](../RUNBOOK.md). Fixtures and placeholders: [../FIXTURES.md](../FIXTURES.md).

| Suite | Feature | Cases | P0 | Document |
|---|---|---:|---:|---|
| SMK | Smoke | 15 | 15 | [SMK-smoke.md](SMK-smoke.md) |

Total: 15 cases.
