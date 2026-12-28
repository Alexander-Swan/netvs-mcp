# Collected Tracepoint Results

Create related tracepoints with `tracepoint_set(message: ..., groupName: ...)`. Messages stay unchanged in Visual Studio and collected results. Values use debugger formatting: strings arrive quoted and escaped (`name="Ann"`).

Use tracepoints when the question is about repeated values or execution order and does not require paused inspection. For example, create a point at the line where `order.Total` is available, with message `order={order.Id} total={order.Total}`, a unique investigation group, and the exact `session`. Start/continue the authorized target, read that group's results, then remove the owned points and clear the group's retained data. Use a stopping breakpoint if the evidence calls for a stack, locals or interactive inspection.

Route tracepoint tools with a single optional `session` selector: a session ID, exact solution name, or full solution path. Ambiguous matches require a unique session ID.

```text
tracepoint_data(groupName: "pricing", session: "...")
tracepoint_data(documentPath: "Order.cs", line: 42, session: "...")
tracepoint_data(session: "...")
```

Select one group, file (optional line), or exact breakpoint name; omit selectors for the session. Groups match case-insensitively; an empty group selects ungrouped points. Records retain group/location, process/thread, debugger generation, sequence and collection time after breakpoint removal. `evaluationError` and message text explain expression failures.

Values whose display needs a method call in the program (for example `DateTimeOffset`, or an object shown through its own `ToString`) are evaluated by Visual Studio's own tracepoint action and still recorded. Function evaluation adds overhead; exact latency depends on the target and debugger. The collector first probes without side effects, so handing off a message such as `{count++} {offset}` does not execute its increment twice. Increments, assignments and calls such as `{offset.ToString()}` go to Visual Studio from the first hit. Values whose type changes between hits are checked per hit until the tracepoint is handed off; later hits stay with Visual Studio until the message changes. Plain fields and side-effect-free expressions disturb the program least. An unresolved handed-off hit is recorded with `evaluationError`; do not treat it as a valid value.

Pass `nextSequence` as `afterSequence` for the next page or later hits. `hasMore: true` means a retained backlog; false flags may be omitted. Keep the same selectors while paging. Default page size is 100; maximum is 500. Reads do not consume records. Sequences persist across debug restarts but reset when VS closes. A returned record's compact `location` includes file, line and column; do not expect separate source fields in MCP output.

`collectionStatus` reports readiness (`waitingForDebugger` before and after a debugging session); `collectionError` explains unavailable locations. Empty results never prove no hits. With several fast threads Visual Studio now and then reports a run of hits with later values, or leaves out the last hits of a thread that ends, without an error; do not use record counts as exact visit counts there. Keep one enabled breakpoint per collected source line; overlaps are reported without guessing message/group identity. Stopping breakpoints behave normally.

The volatile buffer retains records until cleanup or VS closes, without an additional count/message-length limit. Scope points with conditions/hit counts, consume and clear completed investigations, and use file output for long captures, since memory use is unbounded. `retainedRecords`/`matchingRecords` report usage; `truncated` conservatively marks session-wide cleanup after the cursor. Clearing the Debug pane preserves these records.

```text
tracepoint_data_clear(groupName: "pricing", session: "...")
tracepoint_data_clear(documentPath: "Order.cs", line: 42, session: "...")
tracepoint_data_clear(all: true, session: "...")
```

Clear requires one selector or `all: true`; it deletes messages while preserving tracepoints, collection and sequence cursors. `breakpoint_group_remove` removes tracepoints but preserves messages.

## Finish an investigation

When finished, disable/remove the investigation's tracepoints, then clear its results unless preservation is requested. Use its group/source selector; preserve unrelated results. Use `all: true` only for intended session-wide cleanup. Removing tracepoints alone preserves stored messages.

## File output

Pass an absolute `filePath` to `tracepoint_set` to append JSONL hits instead of retaining them in memory. Parent directories must exist. Readers can tail the file while debugging. File records use camelCase (`sequence`, `message`, `name`, `groupName`, `line`, `column`, ...), omit unset fields and the absolute source-file field, and identify the source by exact breakpoint name and source position. Unlike the compact MCP `location`, JSONL retains separate `line`/`column` fields. Tracepoints targeting the same file share one ordered background writer; different files have independent queues. Debug end drains and closes writers. Inspect `tracepoint_data.collectionError` for file failures or queue overflow; affected files are incomplete. File-backed hits are absent from retained memory results. Clearing retained data never deletes files.

## Remove points, optionally saving memory data

Use one tool for a unique exact name or an entire group:

```text
tracepoint_remove(name: "exact tracepoint name", session: "...")
tracepoint_remove(groupName: "pricing", filePath: "C:/traces/pricing.jsonl", session: "...")
```

Supply exactly one of `name`/`groupName`. Group matching is case-insensitive; empty selects ungrouped points. Only continuing tracepoints are removed; stopping breakpoints are preserved. Duplicate exact names are rejected.

Optional `filePath` appends selected memory-backed points' retained hits to JSONL before deletion. It must be absolute with an existing parent directory and cannot be a live capture destination. A dump failure prevents removal. File-backed points are simply removed; their existing files are unchanged. A selection containing only file-backed points ignores the dump path and creates no extra file. In a mixed group only memory-backed points contribute to the dump.

The result reports `matched`, `removed`, and optional `filePath`, `dumpedRecords`, `throughSequence`. Dumping does not clear retained data. It saves a snapshot through that sequence; hits finishing afterward remain in retained data and are not included in the dump. No dump occurs when no points match.
