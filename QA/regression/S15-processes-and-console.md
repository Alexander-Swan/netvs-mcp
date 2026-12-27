# S15 Processes and console — regression cases

Local/debugged processes, attach/detach/terminate, console I/O.

3 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-024](#reg-024--process-names-without-exe) | Process names without .exe | P0 | regression | FX-CONSOLE |
| [REG-029](#reg-029--console_send-submits-lines-on-n) | console_send submits lines on \n | P0 | regression | FX-CONSOLE |
| [REG-030](#reg-030--console_read-without-a-console-fails) | console_read without a console fails | P0 | regression | FX-WINFORMS |

### REG-024 — Process names without .exe

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | debug_attach/process_terminate required the .exe suffix. |
| Fixed in | ec83670 |
| Defect status | fixed |
| Related | S15-002 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `process_list_local` | — | no process named QaHelper: a name lookup can only find the case's own |
| 2 | fixture action | — | start a fresh QaHelper (QaHelper/bin/Debug/net10.0/QaHelper.exe, working folder QaHelper/) with its own console window: Start-Process without redirection, never from a redirected shell, so stdin stays open and it keeps running. Wait for its `start` record in QaHelper/oracle-helper-<pid>.jsonl; save the pid as ${helperPid} and the process start time as ${helperStart} |
| 3 | `process_list_local` | — | exactly one process named QaHelper: id ${helperPid} |
| 4 | `debug_attach` | `{"processName": "QaHelper"}` | attached; process.id is ${helperPid}: the name without .exe resolved |
| 5 | `process_terminate` | `{"processName": "QaHelper"}` | true: the name without .exe resolved for terminate too |
| 6 | fixture action | — | pid ${helperPid} has exited within 10 s; process_list_local shows no QaHelper |

**Expected result**: Names without the .exe suffix resolve the case's own helper for both attach and terminate.

**Independent oracle**: The helper's PID against the OS process list.

**Cleanup**: Owned helper (even after a failure): if pid ${helperPid} still exists with start time ${helperStart}, process_detach(processId=${helperPid}) if it is debugged, then stop exactly that process (Stop-Process -Id ${helperPid}); never stop a QaHelper the case did not start. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### REG-029 — console_send submits lines on \n

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | console_send wrote \n as a plain character without a key code, so a line ending in \n was never submitted. |
| Fixed in | uncommitted |
| Defect status | fixed |
| Related | S15-003 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `process_list_local` | — | no process named QaHelper: a name lookup can only find the case's own |
| 2 | fixture action | — | start a fresh QaHelper (QaHelper/bin/Debug/net10.0/QaHelper.exe, working folder QaHelper/) with its own console window: Start-Process without redirection, never from a redirected shell, so stdin stays open and it keeps running. Wait for its `start` record in QaHelper/oracle-helper-<pid>.jsonl; save the pid as ${helperPid} and the process start time as ${helperStart} |
| 3 | `process_list_local` | — | exactly one process named QaHelper: id ${helperPid} |
| 4 | `console_send` | `{"text": "reg029\n", "target": "${helperPid}"}` | success; backend=windows-console |
| 5 | fixture action | — | wait (max 5 s) for {"kind":"input","line":"reg029"} in QaHelper/oracle-helper-${helperPid}.jsonl |
| 6 | `console_send` | `{"text": "exit\n", "target": "${helperPid}"}` | success |
| 7 | fixture action | — | the helper's `exit` record is written and pid ${helperPid} has ended |

**Expected result**: A line ending in \n reaches the program as one submitted line.

**Independent oracle**: QaHelper oracle input record.

**Cleanup**: Owned helper (even after a failure): if pid ${helperPid} still exists with start time ${helperStart}, process_detach(processId=${helperPid}) if it is debugged, then stop exactly that process (Stop-Process -Id ${helperPid}); never stop a QaHelper the case did not start.

### REG-030 — console_read without a console fails

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp |
| Fixture | FX-WINFORMS |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | console_read on a process without a console returned success with an unrelated Output pane. |
| Fixed in | uncommitted |
| Defect status | fixed |
| Related | S15-004 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWinForms owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWinForms/oracle-winforms-<pid>.jsonl; its pid becomes `${fx.appPid}` and `${fx.winformsPid}`; dropX/dropY come from the ready record; record its start time as ${appStart} |
| 2 | `console_read` | `{"target": "${fx.winformsPid}"}` | failure; reason=no-console; processId=${fx.winformsPid}; no text |

**Expected result**: A process without a console is an explicit no-console failure.

**Independent oracle**: Response metadata.

**Cleanup**: Close the case's own QaWinForms (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.
