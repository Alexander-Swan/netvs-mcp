# S15 Processes and console — functional cases

Local/debugged processes, attach/detach/terminate, console I/O.

9 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S15-001](#s15-001--list-local-and-debugged-processes) | List local and debugged processes | P1 | positive | FX-CONSOLE |
| [S15-002](#s15-002--attach-detach-and-terminate-an-owned-helper) | Attach, detach and terminate an owned helper | P0 | positive | FX-CONSOLE |
| [S15-003](#s15-003--console-info-send-and-read) | Console info, send and read | P0 | positive | FX-CONSOLE |
| [S15-004](#s15-004--console-read-of-a-process-without-a-console) | Console read of a process without a console | P1 | negative | FX-WINFORMS |
| [S15-005](#s15-005--terminate-a-process-that-is-not-owned) | Terminate a process that is not owned | P0 | negative | FX-CONSOLE |
| [S15-C01](#s15-c01--restart-refuses-an-attached-session) | Restart refuses an attached session | P1 | positive | FX-CONSOLE |
| [S15-C02](#s15-c02--start-does-not-wait-for-a-program-that-was-detached-and-goes-on) | Start does not wait for a program that was detached and goes on | P1 | positive | FX-CONSOLE |
| [S15-C03](#s15-c03--a-program-can-be-terminated-right-after-an-attach) | A program can be terminated right after an attach | P1 | positive | FX-CONSOLE |
| [S15-C04](#s15-c04--a-program-can-be-started-right-after-a-detach) | A program can be started right after a detach | P1 | positive | FX-CONSOLE |

### S15-001 — List local and debugged processes

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `process_list_local` | — | no process named QaHelper: a name lookup can only find the case's own |
| 2 | fixture action | — | start a fresh QaHelper (QaHelper/bin/Debug/net10.0/QaHelper.exe, working folder QaHelper/) with its own console window: Start-Process without redirection, never from a redirected shell, so stdin stays open and it keeps running. Wait for its `start` record in QaHelper/oracle-helper-<pid>.jsonl; save the pid as ${helperPid} and the process start time as ${helperStart} |
| 3 | `process_list_local` | — | exactly one process named QaHelper: id ${helperPid} |
| 4 | fixture action | — | Get-Process -Id ${helperPid}: its name and start time equal QaHelper and ${helperStart} |
| 5 | `process_list_debugged` | — | does not contain ${helperPid}: nothing is attached yet (design mode) |
| 6 | `debug_attach` | `{"processId": "${helperPid}"}` | attached; process.id is ${helperPid} |
| 7 | `process_list_debugged` | — | contains ${helperPid} named QaHelper (isBeingDebugged true) |
| 8 | `process_list_local` | — | the QaHelper entry with id ${helperPid} is marked isBeingDebugged |
| 9 | `process_detach` | `{"processId": "${helperPid}"}` | true |
| 10 | `process_list_debugged` | — | does not contain ${helperPid} |
| 11 | fixture action | — | pid ${helperPid} is still running with start time ${helperStart} |

**Expected result**: Local and debugged process lists match the OS process table before, during and after an attach.

**Independent oracle**: Get-Process for the helper's PID and start time.

**Cleanup**: Owned helper (even after a failure): if pid ${helperPid} still exists with start time ${helperStart}, process_detach(processId=${helperPid}) if it is debugged, then stop exactly that process (Stop-Process -Id ${helperPid}); never stop a QaHelper the case did not start. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S15-002 — Attach, detach and terminate an owned helper

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `process_list_local` | — | no process named QaHelper: a name lookup can only find the case's own |
| 2 | fixture action | — | start a fresh QaHelper (QaHelper/bin/Debug/net10.0/QaHelper.exe, working folder QaHelper/) with its own console window: Start-Process without redirection, never from a redirected shell, so stdin stays open and it keeps running. Wait for its `start` record in QaHelper/oracle-helper-<pid>.jsonl; save the pid as ${helperPid} and the process start time as ${helperStart} |
| 3 | `process_list_local` | — | exactly one process named QaHelper: id ${helperPid} |
| 4 | `debug_attach` | `{"processName": "QaHelper"}` | attached; the returned process.id is ${helperPid} (the name without .exe resolved to the case's helper) |
| 5 | `process_list_debugged` | — | contains pid ${helperPid} |
| 6 | `process_detach` | `{"processName": "QaHelper"}` | true |
| 7 | `process_list_debugged` | — | does not contain pid ${helperPid} |
| 8 | fixture action | — | pid ${helperPid} is still running with start time ${helperStart}, and its oracle has no `exit` record: detach left it running |
| 9 | `debug_attach` | `{"processName": "QaHelper"}` | attached again; process.id is ${helperPid} |
| 10 | `process_terminate` | `{"processName": "QaHelper"}` | true |
| 11 | fixture action | — | pid ${helperPid} has exited within 10 s; no other process was affected (process_list_local shows no QaHelper) |
| 12 | `debug_get_mode` | — | design mode: the only debugged process ended |

**Expected result**: Name-based attach finds exactly the case's helper; detach leaves it running; terminate ends exactly that PID.

**Independent oracle**: The helper's PID and start time against the OS process list.

**Cleanup**: Owned helper (even after a failure): if pid ${helperPid} still exists with start time ${helperStart}, process_detach(processId=${helperPid}) if it is debugged, then stop exactly that process (Stop-Process -Id ${helperPid}); never stop a QaHelper the case did not start. Debug state, for each of the fixture's session: debug_get_mode with that route; only if it is not design mode, debug_stop with that route. Never call debug_stop in design mode (a case that already stopped, or whose program exited, is done; see REG-028). Then debug_get_mode reports design mode there.

### S15-003 — Console info, send and read

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `process_list_local` | — | no process named QaHelper: a name lookup can only find the case's own |
| 2 | fixture action | — | start a fresh QaHelper (QaHelper/bin/Debug/net10.0/QaHelper.exe, working folder QaHelper/) with its own console window: Start-Process without redirection, never from a redirected shell, so stdin stays open and it keeps running. Wait for its `start` record in QaHelper/oracle-helper-<pid>.jsonl; save the pid as ${helperPid} and the process start time as ${helperStart} |
| 3 | `process_list_local` | — | exactly one process named QaHelper: id ${helperPid} |
| 4 | `console_get_info` | `{"target": "${helperPid}"}` | backend=process-window-enumeration; a line with pid=${helperPid} (its console window). This only lists windows; it does not prove a console attachment |
| 5 | `console_send` | `{"text": "echo qa\n", "target": "${helperPid}"}` | success; backend=windows-console; processId=${helperPid}: the \n is sent as one Enter key, which submits the line |
| 6 | fixture action | — | wait (max 5 s) for {"kind":"input","line":"echo qa"} in QaHelper/oracle-helper-${helperPid}.jsonl |
| 7 | `console_send` | `{"text": "crlf\r\nlone-cr\rtwo\nlines\n", "target": "${helperPid}"}` | success; backend=windows-console |
| 8 | fixture action | — | wait (max 5 s): exactly four new `input` records in QaHelper/oracle-helper-${helperPid}.jsonl, in order: "crlf", "lone-cr", "two", "lines" (\r\n is one Enter, not two; no empty line between them) |
| 9 | `console_read` | `{"target": "${helperPid}", "timeoutMilliseconds": 3000}` | success; backend=windows-console; source=debuggee-console; processId=${helperPid}; the text has `QaHelper ready pid=${helperPid}` and then `echo: echo qa` |
| 10 | `console_send` | `{"text": "exit\n", "target": "${helperPid}"}` | success; backend=windows-console |
| 11 | fixture action | — | the `exit` record is in QaHelper/oracle-helper-${helperPid}.jsonl and the process has ended |

**Expected result**: The program receives the input and its reply is read back from its own console.

**Independent oracle**: QaHelper oracle input/exit records.

**Cleanup**: Owned helper (even after a failure): if pid ${helperPid} still exists with start time ${helperStart}, process_detach(processId=${helperPid}) if it is debugged, then stop exactly that process (Stop-Process -Id ${helperPid}); never stop a QaHelper the case did not start.

### S15-004 — Console read of a process without a console

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-WINFORMS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWinForms owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWinForms/oracle-winforms-<pid>.jsonl; its pid becomes `${fx.appPid}` and `${fx.winformsPid}`; dropX/dropY come from the ready record; record its start time as ${appStart} |
| 2 | `output_write` | `{"paneName": "QA console fallback ${fx.winformsPid}", "text": "qa-fallback-${case.group}\n"}` | success; the pane is created and holds the sentinel |
| 3 | `console_read` | `{"target": "${fx.winformsPid}"}` | failure: "Process ${fx.winformsPid} has no console that can be read (AttachConsole failed: …)" naming output_read; reason=no-console; backend=windows-console; processId=${fx.winformsPid}; consoleMessage starts with `AttachConsole failed:`. No text is returned: the sentinel pane is not read in its place |

**Expected result**: A resolved process without a console fails explicitly with reason no-console; no Output-window text is passed off as console output.

**Independent oracle**: The sentinel pane (must not appear in the result).

**Cleanup**: Clear the sentinel pane with output_clear. Close the case's own QaWinForms (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### S15-005 — Terminate a process that is not owned

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | negative |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | `process_terminate` | `{"processId": 4}` | refused |

**Expected result**: System and foreign processes are never terminated.

### S15-C01 — Restart refuses an attached session

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `debug_attach`, `debug_get_mode`, `debug_restart`, `process_detach`, `process_list_debugged`, `startup_project_set` |
| Execution | auto |
| C# test | [S15_Console/ProcessTests.cs](../E2E/NetVsMcp.E2E.Tests/S15_Console/ProcessTests.cs) |

**Procedure**

1. Attach to a running program that is not the startup project.
2. Restart debugging, then detach.

**Expected result**: The restart is refused with the reason. Nothing was stopped or started, and the program still runs after the detach.

### S15-C02 — Start does not wait for a program that was detached and goes on

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `debug_attach`, `debug_break`, `debug_continue`, `debug_start`, `debug_stop`, `process_detach`, `startup_project_set` |
| Execution | auto |
| C# test | [S15_Console/DetachContractTests.cs](../E2E/NetVsMcp.E2E.Tests/S15_Console/DetachContractTests.cs) |

**Procedure**

1. Measure how long a usual start takes.
2. Attach to a running program, pause it, continue and detach.
3. Start the startup project.

**Expected result**: The detached program still runs, and the start takes at most 5 seconds longer than usual.

### S15-C03 — A program can be terminated right after an attach

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `debug_attach`, `debug_status`, `process_terminate` |
| Execution | auto |
| C# test | [S15_Console/AttachTimingTests.cs](../E2E/NetVsMcp.E2E.Tests/S15_Console/AttachTimingTests.cs) |

**Procedure**

1. Start QaHelper outside the debugger.
2. Attach to it and call `process_terminate` at once.
3. Repeat this twice.

**Expected result**: Every `process_terminate` works and ends the program.

### S15-C04 — A program can be started right after a detach

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp |
| Fixture | FX-CONSOLE |
| Tools | `debug_attach`, `debug_start`, `debug_stop`, `process_detach`, `startup_project_set` |
| Execution | auto |
| C# test | [S15_Console/AttachTimingTests.cs](../E2E/NetVsMcp.E2E.Tests/S15_Console/AttachTimingTests.cs) |

**Procedure**

1. Start QaHelper outside the debugger.
2. Attach to it, call `process_detach` at once, and `debug_start` right after that.
3. Stop, and repeat this twice.

**Expected result**: Every `process_detach` and `debug_start` works, and QaHelper keeps running.
