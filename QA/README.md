# NetVsMcp QA

The live tests of NetVsMcp are the C# project [QA/E2E/NetVsMcp.E2E.Tests](E2E/NetVsMcp.E2E.Tests/README.md). They start a real Visual Studio with the extension, call its tools on both endpoints (`/mcp` and `/mcp-wu`) and check what the tools did.

This folder holds their code in `E2E/` and what they need besides it: the fixture projects, the rules for a run, and the description of every case. Results, reports and the history of the old suite stay local and are not committed.

## Where things are

| For | Read |
|---|---|
| How the test projects are structured | [E2E/README.md](E2E/README.md) |
| How to run, filter, read and add tests | [the test project's README](E2E/NetVsMcp.E2E.Tests/README.md) |
| How to install a build, the run order, stop rules, release rules and reports | [RUNBOOK.md](RUNBOOK.md) |
| What each fixture project contains | [FIXTURES.md](FIXTURES.md) |
| The cases: steps and expected results | [smoke](smoke/README.md), [functional](functional/README.md), [data](data/README.md), [regression](regression/README.md), [performance](performance/README.md) |

## What decides

- **The case descriptions in this folder define the cases**: what is done, what is expected, the fixture and the priority. The C# tests carry them out under the same IDs. Where the two differ, find out which one is wrong and correct it. This folder is the only source of active QA rules.
- Unit tests in `tests/` and the guides in `BestPractices/` and `docs/` do not define live tests. Agent skills only point here.
- If this folder is missing, say so. Do not write a replacement suite, and do not claim a live result from unit tests.
- Never change a check, limit or timeout to turn a failure into a pass. A difference is a defect of the product or of the test: find out which one.

The commands in these documents start in the root of the repository.

## Layout

| Path | Contents | State |
|---|---|---|
| `E2E/` | The C# projects of the live tests and their solution | **In use** |
| `fixtures/` | The fixture projects and `fixtures.json` | **In use** |
| `catalog/catalog.json` | The 513 cases of the old suite | **In use**, frozen. `CatalogTests` proves that every one exists in C# |
| `harness/drivers/` | C# programs for the analytics and router tests | **In use** |
| `harness/qualification/` | `Run-RouterTests.ps1` and `ProcessJob.cs` | **In use**: they identify the version of the router driver in its results |
| `specifications/` | The tracepoint matrix and the router lifecycle | Reference; the tests name its rows |
| `smoke/`, `functional/`, `data/`, `regression/`, `performance/` | The cases | **In use**, change them together with the tests |
| Anything else in this folder | Results, reports and retired runners | Local history, not committed. Never run it |

Results of live runs are in `_live-test/e2e/`, older ones in `_live-test/qualification/`. Never change either.

## Suites

A test's ID starts with its suite. The code is in `QA/E2E/NetVsMcp.E2E.Tests/<folder>`.

| Suite | Feature | Folder |
|---|---|---|
| SMK | Smoke: one short test per feature | `Smoke` |
| S01 | Discovery, help and guides | `S01_Discovery` |
| S02 | Sessions and routing | `S02_Sessions` |
| S03 | Status, events, logs and analytics | `S03_Status` |
| S04 | Solution and projects | `S04_Projects` |
| S05 | Documents and navigation | `S05_Navigation` |
| S06 | Editing and refactoring | `S06_Editing` |
| S07 | Build, diagnostics and output | `S07_Builds` |
| S08 | IDE windows, commands and tasks | `S08_Ide` |
| S09 | Packages and references | `S09_Packages` |
| S10 | Tests and coverage | `S10_UnitTests` |
| S11 | Debug execution | `S11_Debugger` |
| S12 | Debug inspection and mutation | `S12_Inspection` |
| S13 | Breakpoints and dependencies | `S13_Breakpoints` |
| S14 | Tracepoints ([matrix](specifications/tracepoint-matrix.md)) | `S14_Tracepoints` |
| S15 | Processes and console | `S15_Console` |
| S16 | Modal dialogs | `S16_Dialogs` |
| S17 | Desktop UI automation (`/mcp-wu`) | `S17_DesktopUi` |
| S18 | Web and Blazor (`/mcp-wu`) | `S18_Web` |
| S19 | Languages and regional formats | `S19_Languages` |
| S20 | Workflows and several clients | `S20_Agents` |
| S21 | Performance | `S21_Performance` |
| S22 | Router, handoff and long runs | `S22_Router` |
| S90 | Malformed calls, one per tool argument rule | `S90_MalformedCalls` |

`REG` tests each guard a fixed bug. They are in the folder of the feature they belong to.

## Changing the tests

Change the case description first, then the C# test that carries it out; nothing is generated. The test project's README explains [how to add a test](E2E/NetVsMcp.E2E.Tests/README.md#add-a-test). Then run the self-tests, which need no Visual Studio:

```powershell
dotnet test QA\E2E\NetVsMcp.E2E.Infrastructure.Tests
```

`CatalogTests` compares the tests with the frozen catalog. A new test has to be listed in its `Added` set and described in the document of its suite. A step that is shortened on purpose belongs in `Shortened`, with the reason.
