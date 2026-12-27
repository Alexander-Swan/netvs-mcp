# How the live tests are structured

The live (E2E) tests start a real Visual Studio with the extension, call its MCP tools and check what they did. They are three projects. Open `NetVsMcp.E2E.slnx` to see them together.

| Project | Content | Needs Visual Studio |
|---|---|---|
| [`NetVsMcp.E2E.Tests`](NetVsMcp.E2E.Tests) | **The cases**, and nothing else but the settings of a run | Yes |
| [`NetVsMcp.E2E.Infrastructure`](NetVsMcp.E2E.Infrastructure) | The library that runs the cases. It holds no tests | |
| [`NetVsMcp.E2E.Infrastructure.Tests`](NetVsMcp.E2E.Infrastructure.Tests) | The self-tests: tests of the library, and of rules that all cases have to keep | No |

The cases use the library. The self-tests use both. The library knows neither.

This page says where things are. [The README of the cases](NetVsMcp.E2E.Tests/README.md) explains how to run, read and add tests. The unit tests are in `tests/` and are part of `NetVsMcp.slnx`.

## The cases

Each suite has a folder, and the folder name starts with the suite: case `S13-005` is in `S13_Breakpoints`. `Smoke` holds one short test for each feature and runs first. [`QA/README.md`](../README.md) lists all suites.

A case is a method with `[QaCase]`. The classes in a folder divide its suite by topic. All cases of a class use the same solution, so that a run opens each solution once.

Every case is also described in words in `QA/`, under the same ID. The description defines the case, and the C# test carries it out.

## The library

| Folder | Content |
|---|---|
| `Running/` | `[QaCase]`, the base classes of the cases, running a case, cleanup, settings and results |
| `Steps/` | What a case is written with: `test.Call`, captures and the steps for programs, browsers and records |
| `Tools/` | One class for each MCP tool, with its arguments |
| `Checks/` | The check syntax, such as `"healthy == true"` |
| `IndependentChecks/` | The classes for `VerifiedBy`. They check a result without the tools under test |
| `Scenarios/` | Long procedures that few cases use, such as router handoffs, many tracepoint hits and measurements |
| `Fixtures/` | The copy of the fixtures from `QA/fixtures`, their values and programs |
| `Mcp/` | The connection to the server |
| `VisualStudio/` | The installed build, starting and ending Visual Studio and other processes |

## The self-tests

A self-test is in the folder with the name of the library folder it tests: `Steps/PlaceholderTests.cs` tests placeholders, which are in `Steps/` of the library. Three folders are different:

| Folder | Content |
|---|---|
| `CaseRules/` | Rules that all cases have to keep: IDs and steps as in the catalog, code style, one solution for each class |
| `ScriptedCases/` | Whole cases that run against scripted replies. The right replies pass, and each wrong one has to fail |
| `Support/` | What the self-tests share: `FakeVisualStudio`, which answers like Visual Studio, and `OfflineRun`, a run that uses it |

## What happens when a case runs

1. `RunFixture` starts Visual Studio for the first case. All cases share it and run one at a time.
2. `RunOrder` puts smoke first, then one solution after the other.
3. `CaseRunner` opens the solution of the case and runs its steps and its independent check.
4. `CaseCleanup` restores the state before the case.
5. The results are in `_live-test/e2e/<UTC start time>/report.md`.

## Where to put something new

| New | Place |
|---|---|
| A case | The folder of its suite in `NetVsMcp.E2E.Tests`, and its description in `QA/` |
| An MCP tool | `Tools/` |
| A check from outside the tools | `IndependentChecks/` |
| A step that several cases need | `Steps/`, or `Scenarios/` for a long procedure |
| A base class for the cases of one suite | `Running/` |
| A test of the library | The folder of the same name in `NetVsMcp.E2E.Infrastructure.Tests` |
| A rule for all cases | `CaseRules/` there |

## Run them

From the root of the repository:

```powershell
dotnet test QA\E2E\NetVsMcp.E2E.Infrastructure.Tests
```

runs the self-tests. The cases need a Visual Studio profile with the extension; see [Run the tests](NetVsMcp.E2E.Tests/README.md#run-the-tests).

**Run All** in the Test Explorer of `NetVsMcp.E2E.slnx` starts the cases too, which takes about 45 minutes.
