# NetVsMcp live tests

These tests start a real Visual Studio with the extension, call its MCP tools and check what they did.

[How the live tests are structured](../README.md) describes the projects and folders.

- [Run the tests](#run-the-tests)
- [Read a test](#read-a-test)
- [`[QaCase]`](#qacase)
- [Placeholders: `${...}`](#placeholders-)
- [Checks: `check: [...]`](#checks-check-)
- [Captured values: `capture: [...]`](#captured-values-capture-)
- [Independent checks](#independent-checks)
- [Unexpected dialogs](#unexpected-dialogs)
- [Contract tests](#contract-tests)
- [Performance tests](#performance-tests)
- [Add a test](#add-a-test)

## Run the tests

The live tests need the `QA/fixtures` folder and a Visual Studio profile of their own (a "hive") with the extension installed. The paths and the hive name here are those of the current test setup.

### From a console

Paste one of these lines into PowerShell.

Smoke tests, about 1 minute:

```powershell
cd D:\Work\Learn\dotnet\netvs-mcp\QA\E2E\NetVsMcp.E2E.Tests; dotnet test -s live.runsettings --filter "FullyQualifiedName~.Smoke."
```

All live tests, smoke included, about 45 minutes:

```powershell
cd D:\Work\Learn\dotnet\netvs-mcp\QA\E2E\NetVsMcp.E2E.Tests; dotnet test -s live.runsettings
```

One test:

```powershell
cd D:\Work\Learn\dotnet\netvs-mcp\QA\E2E\NetVsMcp.E2E.Tests; dotnet test -s live.runsettings --filter "Id=S13-005"
```

Tests of the infrastructure, without Visual Studio:

```powershell
cd D:\Work\Learn\dotnet\netvs-mcp\QA\E2E\NetVsMcp.E2E.Infrastructure.Tests; dotnet test
```

`live.runsettings` sets the variables. This does the same without the file, for the rest of the PowerShell window:

```powershell
$env:NETVSMCP_E2E_KEEP_VS="1"; $env:NETVSMCP_E2E_ROOT_SUFFIX="NetVsMcpFaultsQa"
```

### Debug or Release build

The tests run against a Debug or a Release build of the extension. Install the one you want in the test profile, which takes about two minutes, and choose the settings file that goes with it:

| Build | Install | Run |
|---|---|---|
| Debug | `.\Install-Build.ps1 Debug` | `dotnet test -s live.runsettings --filter ...` |
| Release | `.\Install-Build.ps1 Release` | `dotnet test -s live-release.runsettings --filter ...` |

A run is blocked when the test profile holds the other build.

**Before a Release run, close every Visual Studio that has NetVsMcp installed as a Release build, such as your normal one,** and do not open it until the run ends. All Release builds of a Windows user share port 5050 and one router, so the tests would reach your windows too. A run that finds one open at the start is blocked. Debug builds have a port and router of their own, so your Visual Studio can stay open.

Also different in a Release run:
- Its calls are added to your own usage statistics in `%LOCALAPPDATA%\NetVsMcp\Analytics`.
- Tests that call `vs_launch_instance` use the profile `Exp`. They are blocked until it holds a Release build too: `.\Install-Build.ps1 Release -RootSuffix Exp`.
- The unit tests that some cases run are still the Debug ones.

### From Visual Studio

1. Open `QA\E2E\NetVsMcp.E2E.slnx`. It is not part of `NetVsMcp.slnx`.
2. Open **Test > Test Explorer**, right-click a test, class or folder, and choose **Run**.

Visual Studio uses `live.runsettings` by itself. **Run All** runs everything, live tests included, in about 50 minutes.

### Choose tests with `--filter`

`FullyQualifiedName` is the full name of a test: namespace, class and method. `~` means "contains", `=` means "is exactly". The namespaces follow the folders, so `FullyQualifiedName~.Smoke.` runs every test in `Smoke`.

| Filter | Runs |
|---|---|
| `FullyQualifiedName~.S13` | One suite |
| `FullyQualifiedName~SymbolTests` | One class |
| `Id=S13-001` | One test |
| `Tool=breakpoint_set` | Every test that covers this tool |
| `Suite=S13` | One suite, with its regression tests |
| `Priority=P0` | The most important tests |
| `Language=dependent` | Tests that depend on the language |

Combine them with `&` (and), `|` (or) and `!=` (is not). Keep the quotes: `--filter "Suite=S13&Priority=P0"`.

### After a change of the product

The tests check the extension that is installed in the test profile, not the source code. Install the new build there with `Install-Build.ps1`. It keeps a copy in `_live-test/builds`, and a run stops as blocked when the installed extension is not that one.

### Options

Set these like the variables above, or add them to `live.runsettings`:

| Variable | Effect |
|---|---|
| `NETVSMCP_E2E_CONFIGURATION=Release` | The [build under test](#debug-or-release-build). Default Debug |
| `NETVSMCP_E2E_VSIX=<file>` | The `.vsix` that is installed, when `Install-Build.ps1` did not install it |
| `NETVSMCP_E2E_KEEP_VS=1` | Leaves Visual Studio open, so that the next run starts faster |
| `NETVSMCP_E2E_LCID=1049` | Visual Studio's language, here Russian. Default 1033, English |
| `NETVSMCP_E2E_PERFORMANCE=1` | Also runs the [performance tests](#performance-tests). Never set it for a normal run |
| `NETVSMCP_E2E_BASELINE=<folder>` | Earlier runs to judge performance tests by |
| `NETVSMCP_E2E_LONG=1` | Runs the long forms of some functional tests: more data, more rounds, more time |
| `NETVSMCP_E2E_VISIBLE=0` | Hides Visual Studio |

Results go to `_live-test/e2e/<start time>`. `report.md` has the outcome and time of every test, and `logs/<ID>.txt` every step of one.

At its end, a run deletes the `bin`, `obj` and `.vs` folders in its results, about 250 MB. It keeps the records and logs in them, and names in `environment.json` what it could not delete. An interrupted run, or one that left a program running, keeps everything.

Only one live run can work at a time.

Every functional test runs by default. Some of them do something you may notice:
- S22-001, S22-002 and S22-003 open and close up to six more test Visual Studio windows for several minutes. Your own Visual Studio is not used.
- S22-007 changes the port and folders in `%LOCALAPPDATA%\NetVsMcp\settings.json`, which an installed release extension reads too, and restores the file. Do not start your normal Visual Studio during this test. A copy of the file is in the run folder as `settings-before.json`.
- S22-008 runs two harmless programs named `NetVsMcp.Broker.exe` and checks that a starting Visual Studio ends the right one.

## Read a test

```csharp
[QaCase("S13-005", "Invalid locations and paths", Priority.P0, Fixture.Console,
    Tools = "breakpoint_set")]
public Task InvalidLocationsAndPaths() => Run(async test =>
{
    await test.Call(
        new BreakpointSet("${fx.program}", "${fx.debugLine}", groupName: "${case.group}"),
        expect: "bound",
        check: ["ok", @"$ =~ ${run.line} \d+"],
        capture: ["name"]);

    await test.Call(
        new BreakpointSet("${fx.program}", line: 999999, groupName: "${case.group}"),
        expect: "rejected",
        check: ["err", "$text ~ 999999"]);
});
```

(Simplified from the real S13-005.)

| Part | Meaning |
|---|---|
| `Run(async test => ...)` | Prepares Visual Studio, runs the steps, cleans up and records the result |
| `test.Call(...)` | One step: calls one tool and checks its reply |
| `new BreakpointSet(...)` | The tool `breakpoint_set` and its arguments. `NetVsMcp.E2E.Infrastructure/Tools/` has one class for each tool |
| `expect` | A sentence for the reader. It is **not** checked |
| `check` | What must be true of the reply. All entries have to hold |
| `capture` | Values of the reply to keep for later steps |

The first call must succeed, and its result, the breakpoint's name, must contain "line" and a number. The second must be refused, and the reply must mention 999999.

Two more arguments of `test.Call`:
- `route: false` sends the call without the session it would normally go to.
- `select: new(capture, property, value)` takes the captured value from the object whose property has that value.

`test.Step("description", action)` is a step that calls no tool, such as starting a program or comparing records.

## `[QaCase]`

Marks a live test. It replaces xUnit's `[Fact]`.

```csharp
[QaCase("S13-005", "Invalid locations and paths", Priority.P0, Fixture.Console, ...)]
```

| Argument | Meaning |
|---|---|
| `"S13-005"` | The unique ID. The start names the suite; `SMK` is smoke, `REG` a regression test for a fixed bug |
| `"Invalid locations and paths"` | The title shown in the test list |
| `Priority.P0` | How much a failure matters: P0 blocks a release, then P1 and P2 |
| `Fixture.Console` | The solution or program the test works with, see below |

Options:

| Option | Meaning |
|---|---|
| `Tools = "a b"` | The tools the test covers, separated by spaces |
| `VerifiedBy = typeof(...)` | An [independent check](#independent-checks) that also judges the test |
| `Area = "performance"` | The kind of test, if the ID does not show it. Performance tests are skipped by default |
| `Suite = "S13"` | The suite of a regression test, whose ID does not show it |
| `SlowBecause = "..."` | Why the test may take longer than its limit: 10 s for smoke, 60 s for others |
| `OwnInstance = true` | The test closes Visual Studio, so it gets its own |
| `MainSolution = true` | The test uses the main solution, although its fixture has another |

`[DependsOnLanguage]` marks a test that uses names or messages Visual Studio shows in its display language.

### Fixtures

The solutions are in `QA/fixtures`. A run works on a copy, and cleanup restores it after every test.

| `Fixture` | What it is |
|---|---|
| `Console`, `Full` | The main solution, `QaFull.slnx` |
| `Tests`, `Tracepoints`, `VisualBasic`, `FSharp`, `Locale` | Projects of the main solution |
| `WinForms`, `Wpf`, `Web`, `Blazor` | Main solution, plus a running program |
| `Contracts` | The small `LiveFixture.slnx` |
| `Paths` | A solution with a Unicode path |
| `Cpp` | The C++ solution |
| `Multi` | Two Visual Studio instances |
| `None` | Nothing in particular |

All tests of a class must use the same solution, because a run opens each solution only once.

## Placeholders: `${...}`

A placeholder is replaced by its value just before the call. It works in arguments, checks and captures. An unknown one fails the test.

| Placeholder | Value |
|---|---|
| `${fx.<name>}` | A value of the test's fixture, see below |
| `${case.group}` | A breakpoint group of this test alone, such as `s13-005-e2e`. Cleanup removes it |
| `${run.line}` | "line" as Visual Studio writes it in breakpoint names, "строка" in Russian |
| `${run.buildPane}`, `${run.debugPane}`, `${run.solutionExplorer}`, `${run.errorList}`, `${run.outputWindow}` | The names of these panes and windows in Visual Studio's language |
| `${run.sessionId}`, `${run.sessionB}` | The session of the main and of the second Visual Studio |
| `${run.root}` | The folder of this run's results |
| `${nsha:file:<path>}` | A SHA-256 hash of a file, the same for Windows and Unix line ends. `${nsha:<name>}` hashes a captured value |
| `${stopId}`, `${name}`, ... | A value an earlier step captured |

### Where `${fx.*}` values come from

1. **`QA/fixtures/fixtures.json`** holds fixed values. For the console project, `${fx.program}` is `QaConsole/Program.cs` and `${fx.consoleProject}` is `QaConsole`.
2. **`QA:` comments in the fixture's source** give line numbers, so that no test contains one:

   ```csharp
   counter += /*QA:callLine,callColumn*/Double(i); // QA:debugLine
   ```

   `${fx.debugLine}` and `${fx.callLine}` are the number of this line, and `${fx.callColumn}` is the column of `Double`.
3. **The running test** adds some, such as `${fx.appPid}`, the process ID of the program it started.

To add one, add it to `fixtures.json` or put a `// QA:myLine` comment on the line.

## Checks: `check: [...]`

A check is either a keyword or `path operator value`.

| Keyword | Holds when |
|---|---|
| `ok` | the call succeeded |
| `err` | the call was refused. No reply at all, such as a broken connection, is not a refusal |
| `err:invalid_request` | it failed with this error code, or with this text in the reply |
| `poll:20` | always; it repeats the call for up to 20 seconds until the other checks hold |

Without `ok` or `err`, a test does not notice whether the call succeeded. Nearly every step should have one of them.

### Path: which part of the reply

The examples use this reply:

```json
{ "mode": "break", "frames": [ { "name": "Main", "line": 30 }, { "name": "Run", "line": 12 } ] }
```

| Path | Selects | Here |
|---|---|---|
| `$` | the whole reply, read as JSON | the object |
| `$text` | the whole reply as plain text | `{ "mode": ...` |
| `mode` | a field | `break` |
| `frames.[0].name` | an element of a list, counted from 0; `[-1]` is the last | `Main` |
| `..line` | the first field with this name, at any depth | `30` |
| `frames.*.name` | any element: one match is enough | `Main`, `Run` |
| `frames.all*.line` | every element: all must match | `30`, `12` |
| `frames.[?name=Run].line` | the first element with this field value | `12` |
| `frames.[??name=Run]` | a list of all elements with this field value | one element |
| `#frames` | the length of a list or text. A missing one has no length, not even 0 | `2` |
| `a["x.y"]` | a field with a dot in its name | |
| `@nsha:text` | a SHA-256 hash of the value, the same for Windows and Unix line ends | |

### Operator

| Operator | Meaning | Example |
|---|---|---|
| `==`, `!=` | equal, not equal | `mode == break` |
| `>`, `>=`, `<`, `<=` | compares numbers | `#frames >= 2` |
| `~`, `!~` | contains, does not contain; ignores case | `$text ~ 999999` |
| `=~` | matches a regular expression; respects case | `$ =~ line \d+` |
| `has` | contains an object with at least these fields | `frames has {"name":"Main"}` |
| `in`, `notin` | is, is not in a list | `mode in ["break","run"]` |
| `exists`, `!exists` | the field is there, is not there | `..stopId exists` |

- The value may add or subtract: `generation == ${generation}+1`.
- **Missing fields:** `!=`, `!~` and `!exists` hold for a field that is not there. Add `exists` if it has to be.
- **Empty lists:** `all*` over an empty list holds for `!=`, `!~` and `notin` only.

### Examples

| Check | Meaning |
|---|---|
| `["err", "$text ~ 999999"]` | The call must be refused, and the reply must mention 999999 |
| `["ok", "$ == true"]` | It succeeds, and the reply is just `true` |
| `["ok", "#records == 10"]` | It succeeds and returns ten records |
| `["ok", "..outcome =~ ^(running\|stopped)$"]` | The first `outcome` field is one of these two words |
| `["ok", "$ == dbgDesignMode", "poll:20"]` | Visual Studio returns to design mode within 20 seconds |

## Captured values: `capture: [...]`

Keeps a value of the reply. Later steps use it as `${name}`.

| Capture | Keeps |
|---|---|
| `"stopId"` | the first field `stopId`, at any depth. If the whole reply is text, that text |
| `"offset=..nextOffset"` | the value at a path, under the name `offset` |
| `"firstId=..text=~^id=(ui-\d{6});"` | the first group of a regular expression |

```csharp
await test.Call(new DebugWaitForBreak(timeoutSeconds: 60), check: ["ok"], capture: ["stopId", "generation"]);
await test.Call(new DebugExpand("items", "${stopId}", "${generation}"), check: ["ok"]);
```

A few names have a meaning of their own, such as `callerFrame` and `mainThreadId`. They are in `NetVsMcp.E2E.Infrastructure/Steps/Capture.cs`.

## Independent checks

A tool can report success and still be wrong. An independent check looks at something the tool did not supply: a file on disk, a process, or the records a fixture program writes about itself.

```csharp
[QaCase(..., VerifiedBy = typeof(RecordedFactsCheck))]
```

The classes are in `NetVsMcp.E2E.Infrastructure/IndependentChecks/`. A check calls `Require(condition, message)` to judge and `Proven(...)` to record what it saw. If it proves nothing, the test counts as blocked, not as passed.

Some state exists only inside Visual Studio, such as breakpoints and tool windows. Those checks derive from `ReadBackCheck` and read it again through the server. They find a tool that reports a change it did not make, but not a mistake that two tools share.

## Unexpected dialogs

A dialog that interrupts a step is dismissed so that the test can go on, but the test then fails and `report.md` shows the dialog. Only the tests of S16 open dialogs on purpose.

## Contract tests

Some tests work out what to expect from earlier replies or files. They use `Contract` instead of `Run`, and plain C# conditions instead of `check`:

```csharp
public Task PreviewKeepsTheDocument() => Contract(async test =>
{
    var before = await test.Text(document);
    await test.Ok(new EditPreview("insert", document, "text\n", line: 1, column: 1));

    test.Check(await test.Text(document) == before, "The preview did not change the document.");
});
```

| Call | Meaning |
|---|---|
| `test.Ok(...)` | Calls a tool that has to succeed and returns its reply |
| `test.Try(...)` | Calls a tool that may be refused; the test judges the reply |
| `test.Refused(..., reason, message)` | Calls a tool that has to be refused with this error code or text |
| `test.Check(condition, message)` | Fails the test when the condition is false |
| `test.WaitFor(what, probe, seconds)` | Repeats until the probe returns a value |
| `test.Fx("program")` | The value of `${fx.program}` |
| `test.NotCovered(what)` | Notes in the result that something was left out |

## Performance tests

They judge **only** speed, memory and handles. Whether the data is right is the job of a functional test.

| Outcome | Meaning |
|---|---|
| passed | Every measurement is within its limit |
| failed | Something is too slow or too large |
| invalid | A call failed or data was wrong, so the time says nothing |
| blocked | Measured, but there is nothing to compare with |

Whatever the outcome, `report.md` has a section for each test with:
- the time it took
- private memory and handles of the run's Visual Studio before, after and at their peak
- how much data was expected and how much arrived, such as tracepoint records
- every measurement, such as the time per hit, with its baseline and limit

**Limit:** half as much again as the baseline, and never for a difference within the noise, such as 20 ms for a call. The four-hour tests and S21-001 have limits of their own.

**Baseline:** a folder with at least three earlier runs on the same computer. Only runs with correct data can be used.

```csharp
test.Performance.Measure("read of 1 MB: median", milliseconds, "ms", noise: 20);
test.Performance.Measure("rate", hitsPerSecond, "hits/s");          // no noise: reported, not judged
test.Performance.Count("tracepoint records", expected, received);
test.Performance.Judge(test);                                       // last, once the data is known to be right
```

| Performance test | What it measures | The data is checked by |
|---|---|---|
| S14-I01 | Cost of a tracepoint hit | S14-I04 |
| S14-I02 | Hits and reads for every message size | S14-I05 |
| S14-I03 | Memory and handles over four hours | S14-I04 |
| S21-001 | Requests of 1 to 16 clients | S20-005, S20-006, S22-001 |
| S21-002 | Time of each step of six workflows | S05-011 and the test of each tool |
| S21-003 | Calls with growing payloads | S21-005 |
| S21-004 | Start of the host | S21-006 |
| S22-004 | Memory and handles of five instances over four hours | S22-001 |

## Add a test

1. Put it in the folder of its suite, in a class that uses the same solution.
2. Give it a new ID and a method name that says what is tested, without the ID.
3. Use placeholders instead of paths and line numbers, and `${case.group}` for breakpoints.
4. Start every `check` with `ok` or `err`, then check the values that matter.
5. Add an independent check if the result can be seen from outside.
6. Add `[DependsOnLanguage]` if it uses names or messages from Visual Studio.
7. Keep it under a minute.
8. Run the self-tests: they check line length and naming. `CatalogTests` also compares the tests with the frozen old catalog, so a new ID fails there until the switch to these tests is complete.

Each test has to work alone, in any order. Cleanup closes documents, removes breakpoints, stops the debugger and restores files, so a test does not need to.

**Outcomes:** *failed* means a check did not hold. *Blocked* means that the test could not judge anything, for example because Visual Studio has the wrong language. *Invalid* is for performance tests only. All three show as failed in `dotnet test`. If cleanup cannot restore a clean state, the run stops and the remaining tests are recorded as not run.
