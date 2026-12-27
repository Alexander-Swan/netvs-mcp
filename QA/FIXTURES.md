# Fixtures

A fixture is a solution or program that the live tests work with. The projects are in [fixtures/](fixtures/README.md) .

The suite prepares them by itself: it copies `QA/fixtures` into the run folder, writes the data files byte by byte, builds the copy, reads the marked lines and restores the files after every test. Never open the solutions in `QA/fixtures` in the Visual Studio under test.

The code for this is in `QA/E2E/NetVsMcp.E2E.Infrastructure/Fixtures/`. How tests use fixtures and `${...}` placeholders is described in [the test project's README](E2E/NetVsMcp.E2E.Tests/README.md#fixtures).

## Names

The table uses the names of the case descriptions. In C# they are the values of `Fixture`: `FX-CONSOLE` is `Fixture.Console`, `FX-TP` is `Fixture.Tracepoints`, `FX-VB` is `Fixture.VisualBasic`, `FX-FS` is `Fixture.FSharp`, and the others follow the same pattern.

## Fixture projects

| Fixture | Solution (in the run copy) | Contents |
|---|---|---|
| FX-NONE | — | No VS session registered on the endpoint. Close or avoid every owned instance. |
| FX-CONSOLE | `QaConsole.slnx` | `QaConsole/Program.cs`: a 20-iteration loop with locals `counter`, `name`, `items`, `nested.Inner`, `bigList` (10,000), `hot`, `dbl`. Markers `debugLine`, `debugLine2`, `callLine/Column`, `declLine/Column`, `editLine`, `actionLine/Column` (an unused using with the remove-usings fix), `hotLine`, `tpLine`, `throwLine`. A background thread named `qa-worker`. Catches an `InvalidOperationException` ("qa-throw") after the loop. `Shapes.cs` has `IShape` with two implementations. `Diag.cs` is a scratch file; `Messy.cs` has unsorted usings and bad indentation. `Data/CrlfBom.txt`, `Data/LfNoBom.txt` and `Data/Large.txt` (20,000 lines) are generated. Oracle: `oracle-console.jsonl`; the final record has `counter` 380. `QaHelper` echoes stdin lines as `echo: <line>` and stops on `exit`. |
| FX-FULL | `QaFull.slnx` | Every .NET fixture project: QaConsole, QaHelper, QaLib, QaTests, QaWinForms, QaWpf, QaCover, QaWeb, QaBlazor, QaBlazorWasm, QaBlazorAuto (+Client), QaTp, QaVb, QaFs. The FX-CONSOLE values apply. |
| FX-TESTS | `QaFull.slnx` | `QaTests`: `PassingAdd` (`testLine`), `PassingConcat`, `PassingAddTheory`, `FailingFixed` (message `qa-expected-failure`), `SkippedFixed` (`qa-skip`), i.e. 3 passed, 1 failed, 1 skipped. `testName` = `QaTests.CalculatorTests.PassingAdd`. `coveredFile` = `QaLib/Calculator.cs` (`coveredLine` runs, `uncoveredLine` never runs). |
| FX-WINFORMS | `QaFull.slnx` | `QaWinForms`, window "QA WinForms Fixture": `CountButton`, `NameBox`, `List` (with a context menu), `DragSource`, `DropTarget`. Every event goes to `oracle-winforms-<pid>.jsonl` with running counters; the `ready` record holds `dropX`/`dropY` in screen coordinates. `appPid`/`winformsPid` = its PID. `--selftest` closes after 1 s. |
| FX-WPF | `QaFull.slnx` | `QaWpf`, window "QA WPF Fixture": `CountButton`, `CoveredButton` under the sibling `Overlay`, `DisabledButton`, `LateButton` (after 2 s), `RemovedLater` (removed after 3 s), `OpenDialog` (same-process modal), `BigView` (5,000 non-virtualized rows, so more than 4096 elements) and `BoundText` (a broken binding). Oracle `oracle-wpf-<pid>.jsonl`; `ready` holds the CountButton screen rectangle. `QaCover <x> <y> <w> <h> [seconds]` opens a topmost window from another process over that rectangle. |
| FX-WEB | `QaFull.slnx` | `QaWeb` on `http://127.0.0.1:5185/`: `#counter`, `#increment`, `#name`, `#status`, link `/page2`; logs `qa-web-ready` and `qa-increment <n>`; fetches `/api/ping` on load. `/api/stats` returns per-path request counts. Use a dedicated CDP browser profile, never the user's browser. |
| FX-BLAZOR | `QaFull.slnx` | `/counter` with `#count`, `#increment`, `#name`, `#echo` in QaBlazor (server, 5186), QaBlazorWasm (standalone, 5187, start with `dotnet run`) and QaBlazorAuto (auto, 5188). |
| FX-VB | `QaFull.slnx` | `QaVb/Program.vb` (`vbFile`, `vbCallLine/Column`, `vbLoopLine`, a `List(Of Integer)` named `items`) and `Calculator.vb` (`vbDeclLine/Column`). `VbDiag.vb` is the scratch file for `BC30311`. Gate `gate-vb.txt` (`run <n>`, `exit`; lines present at startup are ignored). Create the gate before launch: without it the program writes `start` (`gated: false`), runs 5 visits, writes `exit` and ends. Both modes write `start` and `exit` records; gated mode then writes `ready` once the existing gate lines are counted, and commands go in only after it. Batch records carry `count` and `methodCalls`; `Bump()` increments `methodCalls`, so VB side-effect cases use `{Bump()}` (VB has no `++`). Visit records carry a `token`. `fsFile` = `QaFs/Program.fs`. |
| FX-FS | `QaFull.slnx` | `QaFs/Program.fs` (`fsFile`, `fsLine`). |
| FX-CPP | `QaNative.slnx` | `QaCpp/main.cpp` (`cppLine`), Debug x64 with PDB. Needs the "Desktop development with C++" workload; without it the case is blocked. |
| FX-TP | `QaTp.slnx` | `QaTp/Program.cs`, started with tag `P1` (launch profile). Commands in `gate-P1.txt`: `run <n>`, `threads <t> <n>` (threads `tp-worker-<t>`), `culture`, `noise on|off` (a `Debug.WriteLine` before every tpLine hit), `flood on|off` (4 threads write debug output without a pause, and the main thread 50 lines before every tpLine hit; counter `floodLines`), `exit`; lines already in the file at startup are ignored. Startup writes `start`, `gate` (lines ignored) and then `ready`: append commands only after `ready`, also after a restart or attach. Visit records carry `tid` (managed) and `osTid` (Win32, the id tracepoint records report); each worker writes a `thread-start` record with both. Markers `tpLine`, `tpLine2`, `tpThreadLine`, `tpExitLine`. Variables `i`, `count`, `total`, `items` (100,000), `value`, `when`, `whenOff`, `plain`, `custom`, `display`, `mut`, `token`, `byteMax`, `dbl`, `flag`, `ch`, `en`, `nul`, `arr`, `list`, `obj.Prop`, `nullRef`, `throwing`, `big64k`, `unicodeText`. Counters `count`, `total`, `idx`, `getterCalls`, `methodCalls`, `mutCalls` go to `oracle-P1-<pid>.jsonl` at each batch's start and end; they only change through tracepoint side effects. |
| FX-CONTRACTS | `Contracts/LiveFixture.slnx` | `LiveFixture`, a console program that the contract tests rewrite, and `NoSymbolsFixture`, which it references and which has no PDB. |
| FX-MULTI | `multi/dup/a`, `multi/dup/b`, `multi/copy<n>` | Copies of FX-CONSOLE that the suite makes for each run. Copies a and b share the solution name `QaConsole` (`duplicateName`); `second.solutionPath` is copy b. Each has a unique `markerFile` (`QaConsole/Marker.txt`). |
| FX-PATHS | `QA Проект 漢字/QaPaths.slnx` | `ProjectA` (exe) and `ProjectB`, each with `Shared.cs`. `unicodeFile` = `ProjectA/Файл_日本.cs` with `tpLine`; ProjectA calls it 20 times. |
| FX-LOCALE | `QaFull.slnx` | The Visual Studio under test, started with `/LCID`, FX-FULL open; the FX-TP values apply. The VS language pack for the culture must be installed; if it isn't, mark the case blocked for that culture. |

## Lines and values

Tests never contain line numbers. They come from comments in the fixture source, so an edit of a fixture cannot move a test to another statement:

- `// QA:debugLine` at the end of a line sets `${fx.debugLine}` to its number.
- `/*QA:callLine,callColumn*/` right before a word sets both to its position.

Fixed values, such as `${fx.program}`, are in [fixtures/fixtures.json](fixtures/fixtures.json). Paths are relative to the folder of the solution. The test that starts a program adds its values, such as `${fx.appPid}`.

To see which tests use a value, search for it in `QA/E2E/NetVsMcp.E2E.Tests`.

## Changing a fixture

- Many tests share these projects. After a change, run all tests of the suites that use the solution.
- Do not edit `QaConsole/Data/*.txt`: an editor could change line endings or the byte order mark. The suite writes them.
- The programs write what they did to `oracle-*.jsonl`, and some read commands from `gate-*.txt`. Tests judge the tools by these files, so a program must record facts and never what a test hopes for.
