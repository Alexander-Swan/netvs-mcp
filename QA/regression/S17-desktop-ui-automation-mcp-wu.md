# S17 Desktop UI automation (/mcp-wu) — regression cases

UIA tree/find/get/wait/invoke/value/keys/mouse/capture on owned WinForms/WPF apps.

4 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [REG-008](#reg-008--clicks-never-reach-a-covering-window-or-control) | Clicks never reach a covering window or control | P0 | regression | FX-WPF |
| [REG-025](#reg-025--bounded-ui-element-registry) | Bounded UI element registry | P0 | regression | FX-WPF |
| [REG-031](#reg-031--input-to-disabled-elements-is-refused) | Input to disabled elements is refused | P0 | regression | FX-WPF |
| [REG-032](#reg-032--enabled-state-is-rechecked-after-activation) | Enabled state is rechecked after activation | P0 | regression | FX-WPF |

### REG-008 — Clicks never reach a covering window or control

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | A click could land on a dialog, popup or overlay covering the target. |
| Fixed in | 564f740 |
| Defect status | fixed |
| Related | S17-004 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWpf owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWpf/oracle-wpf-<pid>.jsonl; its pid becomes `${fx.appPid}`; record its start time as ${appStart} |
| 2 | `ui_click` | `{"selector": "id=CoveredButton", "target": "${fx.appPid}"}` | 'covered' error |

**Expected result**: Covered targets refuse input; covering app counters unchanged.

**Independent oracle**: Counters of both apps.

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### REG-025 — Bounded UI element registry

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | The UI automation element registry grew without bound. |
| Fixed in | f3f9173 |
| Defect status | fixed |
| Related | S17-008 |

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
| 10 | fixture action | — | record devenv private bytes, run 3 more rounds of 21 lookups, and record them again; ids keep increasing |
| 11 | `ui_get_element` | `{"selector": "${lastId}", "target": "${fx.appPid}"}` | not found: evicted by the later rounds |

**Expected result**: Only the newest 4096 ids stay registered, current ids resolve to their own elements, and memory stays bounded.

**Independent oracle**: Id numbers against recorded AutomationIds; devenv private bytes before and after.

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### REG-031 — Input to disabled elements is refused

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | ui_click/ui_double_click/ui_right_click/ui_drag sent mouse input to disabled elements and reported success. |
| Fixed in | uncommitted |
| Defect status | fixed |
| Related | S17-007 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWpf owned by this case (QaFull build output, outside the debugger, its own folder as the working folder); wait for its `ready` record in QaWpf/oracle-wpf-<pid>.jsonl; its pid becomes `${fx.appPid}`; record its start time as ${appStart} |
| 2 | fixture action | — | wait (max 10 s) for the `removed` record in QaWpf/oracle-wpf-${fx.appPid}.jsonl (the window is settled) |
| 3 | `ui_click` | `{"selector": "id=DisabledButton", "target": "${fx.appPid}"}` | failure; reason=disabled |
| 4 | `ui_drag` | `{"selector": "id=DisabledButton", "x": 10, "y": 10, "target": "${fx.appPid}"}` | failure; reason=disabled |
| 5 | fixture action | — | no new input record in QaWpf/oracle-wpf-${fx.appPid}.jsonl |

**Expected result**: Disabled elements receive no input and the call fails with reason disabled.

**Independent oracle**: WPF oracle unchanged.

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start.

### REG-032 — Enabled state is rechecked after activation

| Field | Value |
|---|---|
| Area | Regression |
| Priority | P0 |
| Type | regression |
| Endpoint | /mcp-wu |
| Fixture | FX-WPF |
| Languages / cultures | csharp |
| Execution | auto |
| Guards defect | ui_click checked IsEnabled only before activating a covered window; a target disabled by that activation still received the mouse input and the call reported success. |
| Fixed in | uncommitted |
| Defect status | fixed |
| Related | S17-004, S17-007 |

**Steps** (add the fixture's route argument to every call)

| # | Tool | Arguments | Expected |
|---|---|---|---|
| 1 | fixture action | — | start a fresh QaWpf with the argument --disable-on-activate (outside the debugger); wait for its `ready` record in QaWpf/oracle-wpf-<pid>.jsonl, bind appPid and keep its countButton rectangle x,y,width,height; record its start time as ${appStart} |
| 2 | fixture action | — | start QaCover <x> <y> <width> <height> 120 normal over that rectangle: an ordinary (not topmost) window of another process that takes the foreground, so QaWpf is deactivated and arms its handler |
| 3 | `ui_get_element` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | found; no enabled=false (still enabled) |
| 4 | `ui_click` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | failure: "The element is disabled, so the click was not sent. …"; reason=disabled: the tool activated QaWpf to reach the covered button, the Activated handler disabled it, and the state was read again before any input |
| 5 | fixture action | — | QaWpf/oracle-wpf-${fx.appPid}.jsonl has the `disabled-on-activate` record and no `click` record; the QaCover oracle has no `cover-click` record: no mouse input was sent anywhere |
| 6 | `ui_get_element` | `{"selector": "id=CountButton", "target": "${fx.appPid}"}` | the element text includes enabled=false |

**Expected result**: A target disabled while the tool activates its window receives no input; the call fails with reason disabled.

**Independent oracle**: WPF and cover oracles (no click records).

**Cleanup**: Close the case's own QaWpf (even after a failure): if pid ${fx.appPid} still exists with start time ${appStart}, stop exactly that process; never stop an app the case did not start. Stop the case's QaCover the same way if it is still showing.
