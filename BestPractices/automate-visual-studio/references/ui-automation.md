# UI Automation

These tools drive real debuggee windows through UI Automation, mouse events, and SendKeys fallbacks.

```json
ui_capture_window({ "target": "MyApp", "sessionId": "..." })
ui_capture_region({ "x": 0, "y": 0, "width": 800, "height": 600, "sessionId": "..." })
ui_snapshot({ "target": "MyApp", "sessionId": "..." })
ui_get_tree({ "target": "MyApp", "timeoutMilliseconds": 5000, "sessionId": "..." })
ui_find_elements({ "selector": "type=Button", "target": "MyApp", "timeoutMilliseconds": 5000, "sessionId": "..." })
ui_click({ "selector": "id=SubmitButton", "target": "MyApp", "sessionId": "..." })
ui_set_value({ "selector": "id=UsernameBox", "text": "alice", "target": "MyApp", "sessionId": "..." })
ui_send_keys({ "text": "{ENTER}", "target": "MyApp", "sessionId": "..." })
```

Selectors use a small `key=value` language: `id=`, `automationid=`, `name=`, `text=`, `class=`, `classname=`, `type=`, or `controltype=`. Bare selectors match Name, AutomationId, and ClassName.

Inspect with `ui_snapshot`/`ui_get_tree` or `ui_find_elements` before acting. `ui_invoke` uses the UIA Invoke pattern, or a mouse click when the control has none; `ui_set_value` enters a value; `ui_click`, `ui_double_click`, `ui_right_click` and `ui_drag` send real mouse input. `ui_send_keys` uses SendKeys syntax (for example `{ENTER}`), can change focus and is not literal text entry. With a program as `target`, the keys go to its active window; a target that names a window sends them to that window. After an action, read the relevant element/application state or wait for its expected condition; `ui_wait_idle` alone does not prove the business operation completed, and it succeeds with `windowCount: "0"` before the program has shown any window. After a start, use `ui_wait_for_element`; if it fails with an error instead of a timeout while the program is still loading, call it again.

`ui_get_tree` is limited to 200 nodes and four levels, and `ui_find_elements` to 200 matches; use a narrower selector for larger windows. `ui_get_tree` with a window title can still list the program's other windows. In a debugged XAML program, Visual Studio's in-app toolbar appears among the elements; select your own controls with `id=`.

Use generated element IDs from `ui_find_elements`, `ui_get_element`, or `ui_wait_for_element` in follow-up actions to avoid ambiguous text searches.

Choose an explicit process/window `target` when multiple windows could match; repeat the same target and VS route. `id=` is a selector key, not a JSON object. Generated IDs identify observed UIA elements and the registry retains only the latest 4,096 IDs. IDs can expire after lookups, window changes, or element removal; re-query the intended target instead of acting on stale IDs. Windowless controls can have valid IDs without their own native window handle.

Input tools refuse unreachable input: a disabled element fails with `reason: "disabled"` (`ui_get_element` shows `enabled=false`), a modal-disabled target reports `blocked`, and a mouse target still covered after activation fails with `reason: "covered"`, also when the window on top belongs to another program; `ui_invoke` needs no visible point for controls with the Invoke pattern. Activation can change focus/state even when input is refused. They recheck the element before sending input. Re-inspect and resolve the obstruction before retrying; do not blindly repeat a click with an uncertain outcome. `ui_drag` destination `x`/`y` are screen coordinates, not element-relative offsets.

Screenshots return base64 PNG in `value.text`, with `value.metadata.mimeType` and `encoding`. Capture only the authorized target/region.
