# Regression tests

One case per fixed defect or review gate. Each names the defect it guards and must be rerun on every candidate.

These documents define the cases. The C# tests in [QA/E2E/NetVsMcp.E2E.Tests](../E2E/NetVsMcp.E2E.Tests/README.md) carry them out. Run order, evidence and rules: [../RUNBOOK.md](../RUNBOOK.md). Fixtures and placeholders: [../FIXTURES.md](../FIXTURES.md).

| Suite | Feature | Cases | P0 | Document |
|---|---|---:|---:|---|
| S04 | Solution and projects | 1 | 1 | [S04-solution-and-projects.md](S04-solution-and-projects.md) |
| S07 | Build, diagnostics and output | 2 | 2 | [S07-build-diagnostics-and-output.md](S07-build-diagnostics-and-output.md) |
| S09 | Packages and references | 1 | 1 | [S09-packages-and-references.md](S09-packages-and-references.md) |
| S10 | Tests and coverage | 2 | 2 | [S10-tests-and-coverage.md](S10-tests-and-coverage.md) |
| S11 | Debug execution | 3 | 3 | [S11-debug-execution.md](S11-debug-execution.md) |
| S13 | Breakpoints and dependencies | 3 | 3 | [S13-breakpoints-and-dependencies.md](S13-breakpoints-and-dependencies.md) |
| S14 | Tracepoints | 8 | 8 | [S14-tracepoints.md](S14-tracepoints.md) |
| S15 | Processes and console | 3 | 3 | [S15-processes-and-console.md](S15-processes-and-console.md) |
| S16 | Modal dialogs | 1 | 1 | [S16-modal-dialogs.md](S16-modal-dialogs.md) |
| S17 | Desktop UI automation (/mcp-wu) | 4 | 4 | [S17-desktop-ui-automation-mcp-wu.md](S17-desktop-ui-automation-mcp-wu.md) |
| S18 | Web and Blazor (/mcp-wu) | 1 | 1 | [S18-web-and-blazor-mcp-wu.md](S18-web-and-blazor-mcp-wu.md) |
| S19 | Localization and regional behavior | 3 | 3 | [S19-localization-and-regional-behavior.md](S19-localization-and-regional-behavior.md) |

Total: 32 cases.
