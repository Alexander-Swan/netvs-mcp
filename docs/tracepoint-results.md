# Collecting tracepoint results

Create continuing tracepoints with `tracepoint_set` and give related points a group:

```text
tracepoint_set(documentPath: "Order.cs", line: 42,
  message: "price={price}", groupName: "pricing")
tracepoint_data(groupName: "pricing")
```

Tracepoint messages stay clean in Visual Studio and results. Expressions use the debuggee language and support debugger format specifiers; standard VS message keywords are supported. Each record contains the evaluated message, exact breakpoint name, group, source location, process/thread, sequence, debugger generation and collection time. `evaluationError` reports expression failures, also displayed inline in the message.

## Select and read

Omit selectors to read the whole VS session, or supply exactly one of:

- `groupName`: case-insensitive; empty selects ungrouped points.
- `documentPath`, optionally narrowed by a positive `line`.
- `name`: an exact breakpoint name.

Metadata is captured at the hit and remains readable after breakpoint removal. Later group edits do not relabel historical records. Pass `nextSequence` as `afterSequence` for subsequent pages/hits. Default page size is 100; maximum 500. Reads do not consume records or evaluate expressions again. Sequence numbers span debug restarts and reset when VS closes. Cursors ahead of a new collection are rejected.

`collectionStatus` describes readiness: `waitingForDebugger` (before a debugging session starts and again after it ends), `collecting`, or `unavailable`. `collectionError` explains unsupported/ambiguous source locations and reports hits that could not be processed in the latest debugging session. Keep one enabled breakpoint at each collected source line; overlapping breakpoints are reported without guessing group attribution. Collection covers continuing source tracepoints; stopping breakpoints retain normal VS behavior. Empty results never prove no hits.

## Retention and cleanup

Records are retained until explicit cleanup or VS closes, with no additional count or message-length limit. `retainedRecords` and `matchingRecords` expose usage. `truncated` conservatively reports session-wide cleanup after the cursor, including other groups. Clearing the Debug pane does not delete retained records.

```text
tracepoint_data_clear(groupName: "pricing")
tracepoint_data_clear(documentPath: "Order.cs", line: 42)
tracepoint_data_clear(all: true)
```

Clear requires exactly one selector or explicit `all: true`. It deletes stored messages while leaving tracepoints and collection active. `removed`, `remainingRecords` and `nextSequence` describe the result. Sequence numbers never reset. A hit already being evaluated can finish after cleanup.

When finished, disable/remove the investigation's tracepoints, then clear its results unless the user wants them preserved. Use group/source scope; clear the whole session only when intended.

## File output

Supply an absolute `filePath` to `tracepoint_set` to append JSONL hits on the Visual Studio machine instead of retaining those hits in memory. The parent directory must exist. Files are created if missing and appended if existing; concurrent readers can tail them. Each record includes its exact breakpoint name (which names the source file and line), line, group, process/thread, timestamp, debugger generation and session sequence. Keys are camelCase, as in `tracepoint_data` records. File records omit the absolute source path and any unset fields; retained in-memory records keep the path for `documentPath` selection. Sequence describes collection order, not causality between application threads; sequences restart with Visual Studio.

Tracepoints targeting the same normalized path share one bounded queue and background writer. Different destinations drain independently. Debugger callbacks do not perform file I/O. Writers flush each line for live readers and drain/close when debugging ends. Queue overflow and file failures are reported in `tracepoint_data.collectionError`; affected captures are incomplete. Clearing retained data does not delete files. No export or capture start/stop tools are required.

## Remove points, optionally saving memory data

Use one tool for a unique exact name or an entire group:

```text
tracepoint_remove(name: "exact tracepoint name", session: "...")
tracepoint_remove(groupName: "pricing", filePath: "C:/traces/pricing.jsonl", session: "...")
```

Supply exactly one of `name`/`groupName`. Group matching is case-insensitive; empty selects ungrouped points. Only continuing tracepoints are removed; stopping breakpoints are preserved. Duplicate exact names are rejected.

Optional `filePath` appends selected memory-backed points' retained hits to JSONL before deletion. It must be absolute with an existing parent directory and cannot be a live capture destination. A dump failure prevents removal. File-backed points are simply removed; their existing files are unchanged. A selection containing only file-backed points ignores the dump path and creates no extra file. In a mixed group only memory-backed points contribute to the dump.

The result reports `matched`, `removed`, and optional `filePath`, `dumpedRecords`, `throughSequence`. Dumping does not clear retained data. It saves a snapshot through that sequence; hits finishing afterward remain in retained data and are not included in the dump. No dump occurs when no points match.
