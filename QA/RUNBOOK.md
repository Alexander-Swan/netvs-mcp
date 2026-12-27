# Runbook

The rules for a live run, so that its result can be trusted and compared. The commands and filters are in [the test project's README](E2E/NetVsMcp.E2E.Tests/README.md#run-the-tests). Commands start in the root of the repository.

## 1. Channels

| Channel | Endpoint | Visual Studio | Use |
|---|---|---|---|
| Test (default) | `http://127.0.0.1:5051/mcp` and `/mcp-wu` | Its own profile (a "hive"), now `NetVsMcpFaultsQa` | Builds from source |
| Test, Release build | `http://127.0.0.1:5050/mcp` and `/mcp-wu` | The same profile. The user's own Visual Studio has to be closed | Release builds from source |
| Release | `http://127.0.0.1:5050/mcp` and `/mcp-wu`, or the port the user set | The user's normal profile | The installed product only |

- Installing anything into the normal profile needs the owner's explicit OK. So does running the release-only tests, see [section 5](#5-run-order-and-stop-rules).
- Never mix results of different channels.
- Do not start the test profile with `/SafeMode`: it has damaged that profile before.

## 2. What a run records

The suite writes this by itself, into `_live-test/e2e/<UTC start time>/`:
- `environment.json`: the hashes of the VSIX and the installed extension, the Visual Studio version and language, the endpoint, the process it owns, and the instances that were open before;
- `case-ledger.jsonl`: one record for every attempt;
- the evidence listed in [section 8](#8-evidence).

A run is blocked when the installed `NetVsMcp.Vsix.dll` differs from the one in the VSIX. **It compares only this file.** After a change in another project, such as `NetVsMcp.Broker.Core`, make sure that you installed the new build.

Note the commit and `git status --short` yourself when a result will be reported; the suite does not record them.

### 2.1 Closing Visual Studio instances with a QA solution open

An instance whose open solution is a QA fixture may be closed without asking the owner, whoever started it. A QA fixture is a solution under `QA/fixtures/` or a copy of one under `_live-test/`. This covers leftovers of earlier runs and instances blocked by a dialog. Never touch an instance with another solution, or with none.

Do not close it when another session is working in it, or when its run is still active. A run counts as active when files such as `case-ledger.jsonl` or `exchanges.jsonl` in its folder changed in the last 10 minutes.

The suite never kills Visual Studio. It leaves its own instance open for the next run and names it in `_live-test/e2e/kept-visual-studio.json`.

## 3. Install a build for testing

The suite does not install the extension. These steps replace the build in the test profile.

1. Test the extension:

   ```powershell
   dotnet test tests\NetVsMcp.Vsix.Tests
   ```

2. Install it. The script builds it, closes the test Visual Studio that the last run left open, and checks the result. It keeps a copy in `_live-test/builds/<configuration>`:

   ```powershell
   QA\E2E\NetVsMcp.E2E.Tests\Install-Build.ps1 Debug
   ```

   For a Release build, use `Release` and run the tests with `live-release.runsettings`. See [the README](E2E/NetVsMcp.E2E.Tests/README.md#debug-or-release-build) for what must be closed first.

3. Run the smoke tests. They stop at once if the wrong build is installed.

If Visual Studio does not appear in `vs_list_sessions`, read the profile's `ActivityLog.xml` under `%APPDATA%\Microsoft\VisualStudio`. If it names an old extension folder, close the instance and run `/updateConfiguration` again.

## 4. Fixtures

The suite copies `QA/fixtures` into the run folder, builds the copy, reads the marked lines and restores the files after every test. Nothing has to be prepared by hand. Never open the solutions in `QA/fixtures` in the Visual Studio under test. [FIXTURES.md](FIXTURES.md) describes each project.

It also starts the fixture programs and a Chrome or Edge with a profile of its own. It never uses the user's browser.

## 5. Run order and stop rules

| Order | Tests | Rule |
|---|---|---|
| 1 | Self-tests | All must pass |
| 2 | Smoke | All must pass. After a failure, do not go on: the build is not ready |
| 3 | All live tests, English | Go on after failures |
| 4 | Language-dependent tests, Russian | Needed when text, names or dialogs may be affected, and before a release. REG-010, REG-011 and REG-013 run only here |
| 5 | Performance | Only on request, on a quiet computer |

- **One live run at a time.** Runs share the test profile, and those of one build its port. Also check that nobody started one from Test Explorer.
- Leave mouse and keyboard alone where you can. Some tests click in real windows.
- State the expected time before a long run. All live tests take about 45 minutes.
- A failure stays recorded. A later passing rerun does not replace it.

The language-dependent tests, after the English run. The new instance replaces the English one:

```powershell
cd QA\E2E\NetVsMcp.E2E.Tests; $env:NETVSMCP_E2E_LCID="1049"; $env:DOTNET_CLI_UI_LANGUAGE="ru"; dotnet test -s live.runsettings --filter "Language=dependent"; Remove-Item Env:NETVSMCP_E2E_LCID, Env:DOTNET_CLI_UI_LANGUAGE
```

### Performance tests

`NETVSMCP_E2E_PERFORMANCE=1` turns them on. **Always choose them by ID:** S14-I03 and S22-004 take four hours each. They judge only speed, memory and handles, and need a baseline of at least three earlier runs. Without one they are blocked, never passed.

### Release-only tests

S21-001 and S22-004 use the installed product in the normal Visual Studio profile. They need the owner's explicit OK for that run, PowerShell 7 (`pwsh`), and besides the performance option:

| Variable | Value |
|---|---|
| `NETVSMCP_E2E_RELEASE` | `1` |
| `NETVSMCP_E2E_RELEASE_VSIX` | The VSIX that is installed there |
| `NETVSMCP_E2E_RELEASE_ENDPOINT` | Only if the port is not 5050 |
| `NETVSMCP_E2E_ROUTER_BASELINE` | Results of an earlier S21-001 to compare with |

`NETVSMCP_E2E_RELEASE=1` also makes S22-001 and S22-002 use that profile.

### When a build can be released

Every P0 test passes, and no P1 failure is left without an explanation. Name every test that was blocked or not run.

## 6. While tests run

The suite answers dialogs, waits for running operations and cleans up after every test. If it cannot restore a clean state, it stops and records the remaining tests as not run.

When you call the tools of the test instance by hand, follow the same rules.

### Modal dialogs

A dialog in the test instance blocks every later change: debugger tools report `dbgModalBlock`, others `mutation_conflict` or `dialog_blocked`. **Handle it yourself, without asking the owner:**

1. `dialog_list` with the test instance's `sessionId` returns the dialog and its button IDs.
2. Answer with `dialog_respond`. Choose Close, Cancel, OK, then No. Answer "stop debugging?" with No during a test and with Yes during cleanup. Repeat until no dialog is left.
3. If the blocked call returned an operation ID, poll `debug_status(operationId: ...)` until that operation has ended. **Do not send the change again.** Without an ID, look at the actual state first: a missing ID does not mean that nothing happened.
4. An unexpected dialog is a finding, even if everything recovers. Note what caused it.

Never answer dialogs of other Visual Studio instances, except those section 2.1 allows closing. Trust, credential and save questions still need the user's permission.

### After a timeout

A timeout does not cancel the command in Visual Studio. Before anything else, call `session_automation_control` without `paused` and check that no `activeMethod` is left. While one is, send no more changes, not even `debug_stop`. Keep the evidence, then close only the test instance.

## 7. Outcomes

| Outcome | Meaning |
|---|---|
| passed | Every check held, and cleanup succeeded |
| failed | A check did not hold |
| blocked | The test could not judge anything, for example because the language or a program is missing. Name the reason |
| invalid | Performance tests only: a call failed or data was wrong, so the time says nothing |
| skipped | Performance test that was not asked for |
| not run | The run stopped before this test |

`dotnet test` shows blocked and invalid tests as failed. The run's `report.md` tells them apart.

## 8. Evidence

In `_live-test/e2e/<UTC start time>/`:

| File | Contents |
|---|---|
| `report.md` | Outcome and time of every test, and the performance results |
| `logs/<ID>.txt` | Every step of one test |
| `case-ledger.jsonl` | One record for each attempt |
| `environment.json` | What was tested, and with what |
| `exchanges.jsonl` | Every call and reply |
| `dialogs.jsonl` | Dialogs that were answered |
| `build-*.log` | Builds of the fixture solutions |

Keep it local: calls, source text, logs and dumps must not be published. Never edit or delete the results of a run. The suite itself deletes the build output (`bin`, `obj`, `.vs`) in the run folder at the end, except for records and logs; that is not evidence.

## 9. After a run

- `environment.json` lists under `problems` what did not end or could not be restored. It should be empty, or hold only notes.
- S22-007 changes `%LOCALAPPDATA%\NetVsMcp\settings.json`, which the installed extension reads too, and restores it. If the run was interrupted, compare the file with `settings-before.json` in the run folder.
- Tell the user when the run is over and they can use Visual Studio again.

## 10. Report

State:
- which build was tested, and in which language;
- how many tests passed, failed, were blocked, skipped or not run;
- every failure with its cause, and reruns separately from the first result;
- what the run did not cover;
- known defects that are still open.

Never call a run complete while tests that had to run are blocked or not run.
