# Collected Tracepoint Results

Create related tracepoints with `tracepoint_set(message: ..., groupName: ...)`. Messages stay unchanged in Visual Studio and collected results.

```text
tracepoint_data(groupName: "pricing", session: "...")
tracepoint_data(documentPath: "Order.cs", line: 42, session: "...")
tracepoint_data(session: "...")
```

Choose one selector: group, source file with optional line, or exact breakpoint name. Omit selectors to read the session. Group matching is case-insensitive; an empty group selects ungrouped points. Records include captured group/location, process/thread, debugger generation, sequence and collection time. Historical records remain readable after breakpoint removal. `evaluationError` explains failures to evaluate a message expression; errors are also included in the message text.

Pass `nextSequence` as `afterSequence` for the next page or later hits. `hasMore` means a retained backlog. Default page size is 100; maximum is 500. Reads do not consume records. Sequences persist across debug restarts but reset when VS closes.

`collectionStatus` describes collection readiness; `collectionError` explains unavailable locations. Empty results never prove no hits. Keep one enabled breakpoint at each collected source line; overlapping locations are reported instead of guessing which message/group was hit. Stopping breakpoints retain normal VS behavior.

The volatile session buffer retains records until explicit cleanup or VS closes, without an additional count or message-length limit. `retainedRecords` and `matchingRecords` expose usage; `truncated` conservatively reports session-wide cleanup after the cursor. Clearing the native Debug pane does not clear retained records.

```text
tracepoint_data_clear(groupName: "pricing", session: "...")
tracepoint_data_clear(documentPath: "Order.cs", line: 42, session: "...")
tracepoint_data_clear(all: true, session: "...")
```

Clear requires one selector or explicit `all: true`. It deletes stored messages and preserves tracepoints, active collection and sequence cursors. `breakpoint_group_remove` removes tracepoints instead; it does not delete their stored messages.

## Finish an investigation

When finished, disable/remove the investigation's tracepoints, then clear its results unless preservation is requested. Use its group/source selector; preserve unrelated results. Use `all: true` only for intended session-wide cleanup. Removing tracepoints alone preserves stored messages.

## File output

Pass an absolute `filePath` to `tracepoint_set` to append JSONL hits instead of retaining them in memory. Parent directories must exist. Readers can tail the file while debugging. Tracepoints targeting the same file share one ordered background writer; different files have independent queues. Debug end drains and closes writers. Inspect `tracepoint_data.collectionError` for file failures or queue overflow; affected files are incomplete. Clearing retained data never deletes files. Tracepoint tools accept a single optional `session` selector matching a session ID, solution name, or full solution path; ambiguous matches require a unique session ID.

## Remove points, optionally saving memory data

Use one tool for a unique exact name or an entire group:

```text
tracepoint_remove(name: "exact tracepoint name", session: "...")
tracepoint_remove(groupName: "pricing", filePath: "C:/traces/pricing.jsonl", session: "...")
```

Supply exactly one of `name`/`groupName`. Group matching is case-insensitive; empty selects ungrouped points. Only continuing tracepoints are removed; stopping breakpoints are preserved. Duplicate exact names are rejected.

Optional `filePath` appends selected memory-backed points' retained hits to JSONL before deletion. It must be absolute with an existing parent directory and cannot be a live capture destination. A dump failure prevents removal. File-backed points are simply removed; their existing files are unchanged. A selection containing only file-backed points ignores the dump path and creates no extra file. In a mixed group only memory-backed points contribute to the dump.

The result reports `matched`, `removed`, and optional `filePath`, `dumpedRecords`, `throughSequence`. Dumping does not clear retained data. It saves a snapshot through that sequence; hits finishing afterward remain in retained data and are not included in the dump. No dump occurs when no points match.
