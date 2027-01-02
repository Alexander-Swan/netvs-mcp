# Functional tests

Behavior of every advertised tool: positive, negative and state cases per feature, plus schema-derived input validation.

These documents define the cases. The C# tests in [QA/E2E/NetVsMcp.E2E.Tests](../E2E/NetVsMcp.E2E.Tests/README.md) carry them out. Run order, evidence and rules: [../RUNBOOK.md](../RUNBOOK.md). Fixtures and placeholders: [../FIXTURES.md](../FIXTURES.md).

| Suite | Feature | Cases | P0 | Document |
|---|---|---:|---:|---|
| S01 | Discovery, help and guides | 7 | 1 | [S01-discovery-help-and-guides.md](S01-discovery-help-and-guides.md) |
| S02 | Sessions and routing | 9 | 6 | [S02-sessions-and-routing.md](S02-sessions-and-routing.md) |
| S03 | Status, events, logs and analytics | 6 | 2 | [S03-status-events-logs-and-analytics.md](S03-status-events-logs-and-analytics.md) |
| S04 | Solution and projects | 22 | 2 | [S04-solution-and-projects.md](S04-solution-and-projects.md) |
| S05 | Documents and navigation | 22 | 8 | [S05-documents-and-navigation.md](S05-documents-and-navigation.md) |
| S06 | Editing and refactoring | 28 | 21 | [S06-editing-and-refactoring.md](S06-editing-and-refactoring.md) |
| S07 | Build, diagnostics and output | 22 | 9 | [S07-build-diagnostics-and-output.md](S07-build-diagnostics-and-output.md) |
| S08 | IDE windows, commands and tasks | 7 | 0 | [S08-ide-windows-commands-and-tasks.md](S08-ide-windows-commands-and-tasks.md) |
| S09 | Packages and references | 7 | 2 | [S09-packages-and-references.md](S09-packages-and-references.md) |
| S10 | Tests and coverage | 14 | 8 | [S10-tests-and-coverage.md](S10-tests-and-coverage.md) |
| S11 | Debug execution | 34 | 23 | [S11-debug-execution.md](S11-debug-execution.md) |
| S12 | Debug inspection and mutation | 41 | 27 | [S12-debug-inspection-and-mutation.md](S12-debug-inspection-and-mutation.md) |
| S13 | Breakpoints and dependencies | 21 | 9 | [S13-breakpoints-and-dependencies.md](S13-breakpoints-and-dependencies.md) |
| S14 | Tracepoints | 52 | 23 | [S14-tracepoints.md](S14-tracepoints.md) |
| S15 | Processes and console | 9 | 3 | [S15-processes-and-console.md](S15-processes-and-console.md) |
| S16 | Modal dialogs | 6 | 2 | [S16-modal-dialogs.md](S16-modal-dialogs.md) |
| S17 | Desktop UI automation (/mcp-wu) | 10 | 4 | [S17-desktop-ui-automation-mcp-wu.md](S17-desktop-ui-automation-mcp-wu.md) |
| S18 | Web and Blazor (/mcp-wu) | 7 | 3 | [S18-web-and-blazor-mcp-wu.md](S18-web-and-blazor-mcp-wu.md) |
| S19 | Localization and regional behavior | 7 | 4 | [S19-localization-and-regional-behavior.md](S19-localization-and-regional-behavior.md) |
| S20 | Usage-style workflows | 7 | 0 | [S20-usage-style-workflows.md](S20-usage-style-workflows.md) |
| S21 | Performance | 2 | 0 | [S21-payloads-and-startup.md](S21-payloads-and-startup.md) |
| S90 | Schema negatives (generated) | 170 | 0 | [S90-schema-negatives-generated.md](S90-schema-negatives-generated.md) |

Total: 508 cases.
