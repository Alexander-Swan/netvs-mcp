# S17 Desktop UI automation (/mcp-wu) — functional cases

UIA tree/find/get/wait/invoke/value/keys/mouse/capture on owned WinForms/WPF apps.

10 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S17-001](#s17-001--tree-snapshot-find-and-get) | Tree, snapshot, find and get | P0 | positive | FX-WINFORMS |
| [S17-002](#s17-002--invoke-set-value-send-keys) | Invoke, set value, send keys | P0 | positive | FX-WINFORMS |
| [S17-003](#s17-003--mouse-actions-on-the-target) | Mouse actions on the target | P0 | positive | FX-WINFORMS |
| [S17-004](#s17-004--covered-target-refuses-the-click) | Covered target refuses the click | P0 | state | FX-WPF |
| [S17-005](#s17-005--waits) | Waits | P1 | positive | FX-WPF |
| [S17-006](#s17-006--capture-window-and-region) | Capture window and region | P1 | positive | FX-WPF |
| [S17-007](#s17-007--disabled-and-removed-elements) | Disabled and removed elements | P1 | negative | FX-WPF |
| [S17-008](#s17-008--more-than-4096-registered-elements) | More than 4096 registered elements | P1 | state | FX-WPF |
| [S17-C001](#s17-c001--keys-go-to-the-active-window-not-to-a-tool-window-above-it) | Keys go to the active window, not to a tool window above it | P1 | state | FX-WINFORMS |
| [S17-C002](#s17-c002--waiting-for-an-element-from-the-start-of-the-program) | Waiting for an element from the start of the program | P1 | negative | FX-WPF |

### S17-001 — Tree, snapshot, find and get

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WINFORMS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWinForms owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWinForms/oracle-winforms-<pid>.jsonl; its pid becomes `${fx.appPid}` and `${fx.winformsPid}`; dropX/dropY come from the ready record; record its start time as ${appStart} |
| 2 | `ui_snapshot` | `{"target": "${fx.appPid}"}` | one line per top-level window: pid=${fx.appPid}; hwnd=<handle>; title="QA WinForms Fixture"; bounds=x,y,w,h; windowCount matches the lines; no element ids or selectors (ui_snapshot lists windows only) |
| 3 | `ui_get_tree` | `{"target": "${fx.appPid}"}` | element tree under that window: CountButton, NameBox, List, DragSource, DropTarget; nodeCount at most 200 |
| 4 | `ui_find_elements` | `{"selector": "type=button", "target": "${fx.appPid}"}` | the fixture's buttons, each with a ui-NNNNNN id |
| 5 | `ui_get_element` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | element with value/state |

**Expected result**: Elements match the fixture's controls.

**Cleanup**: Close the case's own QaWinForms (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### S17-002 — Invoke, set value, send keys

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WINFORMS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWinForms owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWinForms/oracle-winforms-<pid>.jsonl; its pid becomes `${fx.appPid}` and `${fx.winformsPid}`; dropX/dropY come from the ready record; record its start time as ${appStart} |
| 2 | fixture action | — | QaWinForms/oracle-winforms-${fx.appPid}.jsonl has its `ready` record; note the last `click` and `text` counters (0 if none) |
| 3 | `ui_invoke` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | success, backend uia-invoke-pattern |
| 4 | fixture action | — | exactly one new `click` record in QaWinForms/oracle-winforms-${fx.appPid}.jsonl: the click counter rose by 1 |
| 5 | `ui_set_value` | `{"selector": "id=NameBox", "text": "QA", "target": "${fx.appPid}"}` | success, backend uia-value-pattern |
| 6 | `ui_get_element` | `{"selector": "id=NameBox", "target": "${fx.appPid}"}` | the element text includes value="QA" |
| 7 | `ui_click` | `{"selector": "id=NameBox", "target": "${fx.appPid}"}` | success: NameBox has keyboard focus |
| 8 | `ui_send_keys` | `{"text": "^{END}", "target": "${fx.appPid}"}` | success: the caret is at the end of NameBox |
| 9 | `ui_send_keys` | `{"text": "abc", "target": "${fx.appPid}"}` | success |
| 10 | `ui_get_element` | `{"selector": "id=NameBox", "target": "${fx.appPid}"}` | the element text includes value="QAabc" exactly |
| 11 | fixture action | — | QaWinForms/oracle-winforms-${fx.appPid}.jsonl has new `text` records "QA", "QAa", "QAab", "QAabc" in that order (one per change), and no new `click` record after the invoke's |

**Expected result**: Invoke raises the click counter once; NameBox ends with exactly "QAabc".

**Independent oracle**: QaWinForms oracle file (click counter; text records).

**Cleanup**: Set NameBox back to empty with ui_set_value (text ""). Close the case's own QaWinForms (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### S17-003 — Mouse actions on the target

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WINFORMS |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWinForms owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWinForms/oracle-winforms-<pid>.jsonl; its pid becomes `${fx.appPid}` and `${fx.winformsPid}`; dropX/dropY come from the ready record; record its start time as ${appStart} |
| 2 | `ui_click` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | click counter +1 |
| 3 | `ui_double_click` | `{"selector": "id=List", "target": "${fx.appPid}"}` | double-click counter +1 |
| 4 | `ui_right_click` | `{"selector": "id=List", "target": "${fx.appPid}"}` | context menu |
| 5 | `ui_drag` | `{"selector": "id=DragSource", "x": "${fx.dropX}", "y": "${fx.dropY}", "target": "${fx.appPid}"}` | dropped |

**Expected result**: Each counter increments exactly once.

**Cleanup**: Close the case's own QaWinForms (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### S17-004 — Covered target refuses the click

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P0 |
| Type | state |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |
| Review gate | ui-mouse-ownership |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start QaWpf (owned, outside the debugger) and wait for its `ready` record in QaWpf/oracle-wpf-${fx.appPid}.jsonl; bind appPid and keep its countButton rectangle x,y,width,height; record its start time as ${appStart} |
| 2 | fixture action | — | start QaCover <x> <y> <width> <height> 120 from another process over that rectangle (a topmost window) and wait until it shows |
| 3 | `ui_click` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | failure: "The element is covered by another window, so the click was not sent. Bring the target window to the front and retry, or use ui_invoke."; reason=covered (activating QaWpf cannot lift it above a topmost window) |
| 4 | fixture action | — | no new `click` record in QaWpf/oracle-wpf-${fx.appPid}.jsonl and no `cover-click` in QaCover's oracle; close QaCover |
| 5 | `ui_invoke` | `{"selector": "id=OpenDialog", "target": "${fx.appPid}"}` | success; backend=uia-invoke-pattern (the modal opens; invoke uses no mouse input) |
| 6 | `ui_wait_for_element` | `{"selector": "name=QA Dialog", "target": "${fx.appPid}", "timeoutMilliseconds": 5000}` | success: the same-process dialog window |
| 7 | fixture action | — | compare the dialog's bounds with the countButton rectangle: this run's next step is only meaningful if the dialog covers the button's centre; if it does not, record the geometry and mark the next step not applicable |
| 8 | `ui_click` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | failure: "The element is covered by another window, so the click was not sent. Bring the target window to the front and retry, or use ui_invoke."; reason=covered (another window of the same process is at the point) |
| 9 | `ui_invoke` | `{"selector": "name=Cancel", "target": "${fx.appPid}"}` | success: the dialog closes |
| 10 | fixture action | — | a `dialog` record with text Cancel in QaWpf/oracle-wpf-${fx.appPid}.jsonl; still no new `click` record |
| 11 | `ui_click` | `{"selector": "id=CoveredButton", "target": "${fx.appPid}"}` | failure: "The element is covered by another window, so the click was not sent. Bring the target window to the front and retry, or use ui_invoke."; reason=covered (the sibling Overlay is the element at the point) |
| 12 | fixture action | — | no `covered-click` and no `overlay-click` record |
| 13 | `ui_click` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | success (positive control: nothing covers it now) |
| 14 | fixture action | — | exactly one new `click` record |

**Expected result**: No click lands on the covering window or control; an uncovered click still works.

**Independent oracle**: Counters of both apps.

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start. Stop the case's QaCover the same way if it is still showing.

### S17-005 — Waits

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start QaWpf fresh; as soon as its `ready` record appears (LateButton is added 2 s later), run the next step; record its start time as ${appStart} |
| 2 | `ui_wait_for_element` | `{"selector": "id=LateButton", "target": "${fx.appPid}", "timeoutMilliseconds": 5000}` | success with the element and its ui-NNNNNN elementId, returned after the oracle's `late-shown` record, not before |
| 3 | `ui_wait_idle` | `{"target": "${fx.appPid}", "timeoutMilliseconds": 5000}` | success; backend=process-input-idle; windowCount >= 1 |
| 4 | `ui_wait_for_element` | `{"selector": "id=Never", "target": "${fx.appPid}", "timeoutMilliseconds": 500}` | failure: "Timed out waiting for UI element." after about 0.5 s |

**Expected result**: Waits return when the condition holds and time out otherwise.

**Independent oracle**: Oracle `late-shown` time against the call's start and end.

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### S17-006 — Capture window and region

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | positive |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWpf owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWpf/oracle-wpf-<pid>.jsonl; its pid becomes `${fx.appPid}`; record its start time as ${appStart} |
| 2 | `ui_capture_window` | `{"target": "${fx.appPid}"}` | image of the window |
| 3 | `ui_capture_region` | `{"x": 0, "y": 0, "width": 200, "height": 100}` | image 200x100 |

**Expected result**: Images have the requested size and show the target.

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### S17-007 — Disabled and removed elements

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWpf owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWpf/oracle-wpf-<pid>.jsonl; its pid becomes `${fx.appPid}`; record its start time as ${appStart} |
| 2 | fixture action | — | wait (max 10 s) for the `removed` record in QaWpf/oracle-wpf-${fx.appPid}.jsonl: QaWpf removes RemovedLater 3 s after `ready`, so the absence checks below may only run after this record |
| 3 | `ui_get_element` | `{"selector": "id=DisabledButton", "target": "${fx.appPid}"}` | success; the element text includes enabled=false |
| 4 | `ui_click` | `{"selector": "id=DisabledButton", "target": "${fx.appPid}"}` | failure: "The element is disabled, so the click was not sent. …"; reason=disabled; backend=uia-input |
| 5 | `ui_double_click` | `{"selector": "id=DisabledButton", "target": "${fx.appPid}"}` | failure; reason=disabled |
| 6 | `ui_right_click` | `{"selector": "id=DisabledButton", "target": "${fx.appPid}"}` | failure; reason=disabled |
| 7 | `ui_invoke` | `{"selector": "id=DisabledButton", "target": "${fx.appPid}"}` | failure: "The element is disabled, so the invoke was not sent. …"; reason=disabled; backend=uia |
| 8 | `ui_get_element` | `{"selector": "id=RemovedLater", "target": "${fx.appPid}"}` | failure: "No matching UI element was found." |
| 9 | `ui_click` | `{"selector": "id=RemovedLater", "target": "${fx.appPid}"}` | failure: "No matching UI element was found for click." |
| 10 | fixture action | — | no new `click` or other input record in QaWpf/oracle-wpf-${fx.appPid}.jsonl |

**Expected result**: Removed elements report not found; input to a disabled element is refused with reason disabled and nothing is sent.

**Independent oracle**: WPF oracle unchanged.

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### S17-008 — More than 4096 registered elements

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWpf owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWpf/oracle-wpf-<pid>.jsonl; its pid becomes `${fx.appPid}`; record its start time as ${appStart} |
| 2 | fixture action | — | QaWpf's `ready` record is written; BigView holds 5,000 list items |
| 3 | `ui_find_elements` | `{"selector": "type=listitem", "target": "${fx.appPid}"}` | 200 elements (the per-lookup cap), each with a ui-NNNNNN id; save the first one's id as ${firstId} and its AutomationId — capture: firstId, firstId=..text=~^id=(ui-\d{6});, firstAutomationId=..text=~automationId="([^"]+)" |
| 4 | fixture action | — | repeat the same ui_find_elements call 20 more times (21 calls, 4,200 registrations); the ids are distinct and increase by one. Save the last call's last id as ${lastId} with its AutomationId; with N its number, set ${keptId} = ui-(N-4095) and ${evictedId} = ui-(N-4096), and note the AutomationId each was registered for |
| 5 | `ui_get_element` | `{"selector": "${lastId}", "target": "${fx.appPid}"}` | resolves to the element it was registered for (same AutomationId Row<k>), not to its window |
| 6 | `ui_get_element` | `{"selector": "${keptId}", "target": "${fx.appPid}"}` | resolves to its own element: the 4096th newest id is still registered |
| 7 | `ui_get_element` | `{"selector": "${evictedId}", "target": "${fx.appPid}"}` | not found: the 4097th newest id was evicted |
| 8 | `ui_get_element` | `{"selector": "${firstId}", "target": "${fx.appPid}"}` | not found: evicted |
| 9 | `ui_find_elements` | `{"selector": "id=Row4999", "target": "${fx.appPid}"}` | a fresh lookup still works; its id is N+1 |

**Expected result**: Exactly the newest 4096 ids resolve, each to its own element; older ids report not found; lookups keep working.

**Independent oracle**: Id numbers against the BigView AutomationIds recorded at registration.

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### S17-C001 — Keys go to the active window, not to a tool window above it

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | state |
| Endpoint | /mcp-wu |
| Fixture | FX-WINFORMS |
| Tools | `ui_click`, `ui_get_element`, `ui_send_keys` |
| Execution | auto |
| C# test | [S17_DesktopUi/InputTests.cs](../E2E/NetVsMcp.E2E.Tests/S17_DesktopUi/InputTests.cs) |

**Procedure**

1. Start `QaWinForms --tool-window`. It shows a second window with a text box; that window belongs to the main one and lies above it.
2. Click `NameBox` in the main window and send the keys `main` with the process as the target.
3. Click `ToolBox` in the tool window and send the keys `tool` the same way.
4. Read both boxes.

**Expected result**: `NameBox` has the text `main` and `ToolBox` has the text `tool`.

### S17-C002 — Waiting for an element from the start of the program

| Field | Value |
|---|---|
| Area | Functional |
| Priority | P1 |
| Type | negative |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Tools | `debug_start`, `debug_stop`, `startup_project_set`, `ui_wait_for_element` |
| Execution | auto |
| C# test | [S17_DesktopUi/ElementTests.cs](../E2E/NetVsMcp.E2E.Tests/S17_DesktopUi/ElementTests.cs) |

**Procedure**

1. `startup_project_set` QaWpf.
2. `debug_start`, then at once `ui_wait_for_element` `id=CountButton` in QaWpf with a timeout of 30 seconds, then `debug_stop`. Do this five times.

**Expected result**: Every wait returns the button. None fails with an error, although the window does not exist yet when the wait begins.
