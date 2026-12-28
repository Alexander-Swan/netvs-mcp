# Breakpoints And Tracepoints

```json
breakpoint_set({ "documentPath": "D:\\Work\\App\\Program.cs", "line": 42, "groupName": "investigation", "sessionId": "..." })
breakpoint_list({ "sessionId": "..." })
breakpoint_remove({ "name": "<unique exact name returned by breakpoint_set>", "sessionId": "..." })
breakpoint_enable({ "name": "<unique exact owned name>", "enabled": false, "sessionId": "..." })
breakpoint_group_list({ "sessionId": "..." })
breakpoint_group_enable({ "groupName": "scenario-name", "enabled": false, "continueExecution": false, "sessionId": "..." })
breakpoint_group_remove({ "groupName": "scenario-name", "sessionId": "..." })
```

`breakpoint_set` options `condition`, `actionMessage`, `continueAfterAction`, `hitCount`, `hitCountType`, `dependsOnBreakpointName`, and `groupName`.

Use `dependsOnBreakpointName` with the exact, unique name of an existing stopping breakpoint to configure Visual Studio's **Only enable when the following breakpoint is hit** relationship. Non-stopping tracepoint prerequisites are currently unsupported. Requires updated VSIX/native dependency support; unsupported requests fail before creation. `dependencyEnforced: true` confirms the relationship, not whether the prerequisite has fired. `dependencyEnforced: false` with `dependencyError` means the relationship could not be read; report that reason instead of assuming the dependency works. `false` without `dependencyError` means Visual Studio reports no relationship (the checkbox was cleared or the prerequisite deleted). Older extensions return a warning when they only retain metadata. Deleting the prerequisite converts native dependents to ordinary breakpoints.

Pass literal code conditions, not HTML-encoded text: use `count > 3`, `a && b`, and `x => x.Id == id`.

For inspection, set the breakpoint on or after the line where the needed values are available. Do not stop before variables are declared and then manually reconstruct their values when stepping or moving the breakpoint would expose the live runtime values.

For known values over many hits, use a continuing `tracepoint_set` instead of repeatedly stopping, reading, and continuing. Use a stopping breakpoint when the question needs paused stack/locals, expansion, stepping or exception evidence. Both kinds affect timing; keep conditions and expressions focused and avoid side effects unless intended. Native dependent breakpoints follow Visual Studio's enable/re-arm behavior; the configured link does not establish that a prerequisite remains satisfied forever after one hit.

Group breakpoints created for one investigation. When finished, disable or remove only the breakpoints you created. Clear that investigation's collected messages with `tracepoint_data_clear` unless preservation is requested; removing tracepoints does not clear their results. Then continue execution if the debuggee is paused and the user did not ask to stop.

Group enable/disable preserves execution unless `continueExecution: true` is explicitly requested. Use that option only when continuing is intended, not merely to change breakpoint state.

If a breakpoint does not bind, use `module_list` in break mode to check the loaded binary path and symbol association, then request symbol-search diagnostics if needed. See `modules-symbols.md`; loaded symbols alone do not guarantee a bindable source line.

Re-list after mutations to verify breakpoint state.

An exact repeat at the same statement, with the same condition, hit count, and action, is rejected, and so is a dependent point (`dependsOnBreakpointName`) at a statement that already has a breakpoint; Visual Studio can otherwise merge points, and the tool reports that rather than claiming a distinct point. Use groups to track owned points and do not remove unrelated colocated points. `tracepoint_set` and `breakpoint_set(actionMessage: ..., continueAfterAction: true)` both collect messages without pausing.

Visual Studio names breakpoints after their location in its display language (for example `Program.cs, строка 42`), so pass returned names back unchanged instead of building or parsing them. Because of this naming, a stopping breakpoint and a tracepoint on the same line share a name. `breakpoint_remove` and `breakpoint_enable` reject a name that matches more than one breakpoint and change nothing; select by group instead. `documentPath` with `line` acts on every breakpoint and tracepoint on that line.

Create continuing tracepoints with `tracepoint_set(documentPath: ..., line: ..., message: ..., groupName: ..., filePath: ..., session: ...)`; omit filePath to retain hits in memory. For collected messages, use `tracepoint_data(groupName: ...)` or select a source location. See [tracepoint results](tracepoint-results.md) for collection status, paging and cleanup.

Use `tracepoint_remove(name: ..., session: ...)` for one exact tracepoint or `tracepoint_remove(groupName: ..., session: ...)` for a group. Optional `filePath` dumps retained memory-backed data before removal; already file-backed points are only removed. Stopping breakpoints and existing trace files are preserved.
