# QA entrypoint

The live tests are the C# project `QA/E2E/NetVsMcp.E2E.Tests`, which carries out the cases. The case descriptions, fixtures, prerequisites, run rules and reporting live in `QA/`. Read `QA/README.md`, then `QA/RUNBOOK.md` and `QA/E2E/NetVsMcp.E2E.Tests/README.md`.

Run them from `QA/E2E/NetVsMcp.E2E.Tests` with `dotnet test -s live.runsettings`: no filter for a full campaign, `--filter "Id=<case ID>"` for focused cases. Each run writes its case-by-case report to `_live-test/e2e/<UTC start time>/report.md`. Validate offline with `dotnet test --filter "FullyQualifiedName~.Offline."`.

This file deliberately defines no independent test sequence or acceptance criteria. Legacy plans/runners and `_live-test` snapshots are historical evidence, not alternatives to this suite. If the QA tree is unavailable, report that prerequisite instead of inventing or reviving a suite.
