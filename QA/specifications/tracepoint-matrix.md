# Tracepoint scenario matrix

## Scope and execution rules

Its cases run as suite S14 of the QA catalog. Follow [QA/RUNBOOK.md](../RUNBOOK.md) for the environment, ownership, routing, evidence and cleanup rules. This is a test specification, not a record of completed tests. Validate the actual candidate through MCP; use unit/integration tests to force races and failures that cannot be produced reliably live.

Discover the current `tracepoint_set`, `tracepoint_data`, `tracepoint_data_clear`, `tracepoint_remove`, breakpoint/group/dependency tools and debugger tools on each selected endpoint. Read their live descriptions and the debugger guide's tracepoint reference through `netvs_get_best_practices`. Reconcile this plan with the live contract; record discrepancies as documentation/behavior issues rather than silently changing expectations. Do not invent tool parameters from examples: inspect the schema, especially the `session` selector.

Run all core cases in Debug Experimental against the exact source candidate. Repeat core live behavior in installed Release only when that candidate is installed and verified; Release installation is a separate authorized operation. Never use an unrelated user's debuggee or remove its breakpoints/results. Give each campaign a unique group and each file a unique path under its evidence root.

## Latest review regression gates (2026-12-17)

Run these gates before the long performance/soak campaign. They describe review findings to reproduce and validate against the current candidate, not assumptions that a fix is already present. Preserve the failing baseline, any implementation diff and the passing rerun separately. A helper test that merely repeats the implementation's classification decision does not establish correct live behavior.

### R01. Calls refused by the preliminary check must still produce valid results

1. Prepare an owned managed fixture with a method/getter requiring real debuggee execution rather than debugger simulation. Include a counter or oracle marker so execution count is observable. First prove, in a separate matched native VS tracepoint run, that the expression is evaluable and produces the expected value. Do not use a compiler error, unavailable symbol or method that VS itself cannot evaluate as this fixture.
2. Use the identical expression in a NetVsMcp tracepoint. Include a direct call, a getter, a nested call and a message combining the call with `{count++}` in both orders. Run at least three qualifying visits per variant.
3. Verify the side-effect-free preliminary check performs no persistent mutations. If the engine refuses the call with a side-effect flag, that refusal must not force it into a collector path that cannot execute it. Assert the final rendered result matches the native reference, one record per visit, and the independent counters show exactly the intended executions.
4. Repeat with memory and JSONL output, and in VB where supported. Retain native-reference output, collector output, final counter values and any evaluation errors. An inline "cannot be called in this context" error for an otherwise valid native expression fails this gate; do not accept it merely because a classifier unit test expects `RunInCollector`.
5. Add automated coverage for a refused side-effect-free result followed by an expression requiring real execution. Check the routing/evaluation sequence and final behavior, including the no-double-execution invariant, rather than only the enum returned by `Classify`.

### R02. First-hit classification must not hide later display requirements

1. Put one tracepoint with an unchanged message such as `value={value}` on a single loop statement. Declare `value` as `object` or the language equivalent. Feed values in order: `null`, an integer, a `DateTimeOffset`, a custom object whose display requires a real call, then a simple value again. Keep the same breakpoint, source location, group and debug session throughout.
2. Use a separate deterministic native VS tracepoint run to establish each expected display. Compare every collected hit by iteration token. A successful first hit cannot justify later `{TypeName}` placeholders or collector-only errors when native VS can display the value.
3. Repeat with a stable declared type whose getter/display takes a different runtime branch, a generic method instantiated for different types, and alternating values on two threads. Repeat across a debug restart without editing the tracepoint message. Include a second expression with an observable side effect, in both positions, to prove any route change does not repeat earlier evaluation.
4. A route may remain with VS after fallback if values and side effects stay correct; do not mandate a particular cache implementation. Require safe reclassification or equivalent behavior before persistent evaluation when the cached decision no longer suffices.
5. Add an automated multi-hit regression that exercises the observer's check/evaluate/handoff flow. A test asserting that `KeepWithCollector` persists is not sufficient. Run memory and file variants and retain all expected/actual displays and counters.

### R03. Group-scoped removal dumps must honor case-insensitive identity

1. In an entirely owned group, create a memory tracepoint in group `pricing`, collect a known finite batch, then remove it without dumping or clearing its retained data.
2. Recreate the point at the same location with the same exact VS-generated name and group `PRICING`; verify the name really matches, otherwise establish the equivalent state in an automated store test. Collect a second batch. Also retain a batch under a genuinely different group at that location and verify it is excluded from this dump.
3. Confirm `tracepoint_data(groupName: "pRiCiNg")` selects both case-equivalent batches. Remove the current point with `tracepoint_remove(groupName: "pRiCiNg", filePath: <new absolute path>)`.
4. Assert the dump contains exactly both case-equivalent batches, with original captured group spelling preserved, and no different-group batch. Check `dumpedRecords`, unique sequence/value tokens and `throughSequence`; memory history remains readable. Repeat with an existing append destination, an exact-name removal and a mixed memory/file-backed group. File-backed hits must still be excluded from the memory dump.
5. Add a focused store regression: capture one source with `GroupName="pricing"`; call `DumpAsync` with the same name/file/line but `GroupName="PRICING"`; expect one exported record. Add a different-group negative control and ungrouped control. Run culture-sensitive cases under Turkish culture; comparison follows the documented ordinal case-insensitive group contract, not the current UI culture.

Record R01-R03 explicitly in the final report and map them to C10/C11/G07 below. Unit-only evidence can prove dump matching, but live removal must still be checked. Routing gates require live engine evidence as well as automated regression coverage. If fixtures or engine capabilities cannot be established, mark the corresponding gate blocked rather than passed.

## Coverage ledger and independent oracle

Assign every row below a case ID such as `TP-E03`, record exact fixture revision, language, engine, culture, route, arguments, expected/actual results, raw response/output evidence and cleanup. Each row containing alternatives expands into separate subcases. Track `passed/failed/blocked/not-run/not-applicable`; an unsupported engine needs an explicit capability boundary. Full completion requires all mandatory supported combinations, with no unexplained gaps.

Build a deterministic console fixture with command-controlled gates, a fixed N-iteration loop, named threads, two owned processes, and a durable independent oracle (for example a separate application JSON file). Include unique iteration/thread/process/value tokens. Use a stopping checkpoint after a finite batch to inspect final counters; tracepoint hits themselves must continue. Do not use the collector's records as the oracle for their own correctness. Compare hit counts to qualifying application visits; for threads require unique tokens and per-thread ordering, not a global causal order.

The fixture needs primitive/nullable/enum/string/array/list/object/dynamic/generic values, plain and overridden ToString types, DebuggerDisplay, getters/methods with counters, DateTime/DateTimeOffset, exceptions, async code, cancellation and controlled exit. Add equivalent VB, F# and native C++ fixtures for supported syntax/engines. Keep PDBs and executable lines stable; record 1-based tool line/column and verify the bound source statement.

## Matrix

| Dimension | Required values |
|---|---|
| Source/engine | C# managed .NET, VB managed, F# where supported, native C++ with PDB; framework and modern .NET managed targets where available; mixed-mode if advertised. |
| Launch | Started through tool, attached owned process, already-running collection, restart, natural exit, controlled stop, crash, VS reopen. |
| Storage | Memory, one JSONL file, shared normalized file path, independent files, mixed group, removal dump. |
| Evaluation | Literal/keyword/primitive/object, simulated call, real-call fallback, compile/runtime errors, side effects, long/Unicode content. |
| State | Enabled/disabled/conditional/hit-count, group changes, overlapping locations, prerequisite dependencies. |
| Concurrency | Single thread, multiple threads, two processes, concurrent readers/clear/remove, router-only handoff. |
| Culture | English; decimal-comma and non-English date culture; Turkish casing; Japanese/Chinese Unicode; actual non-English VS diagnostics. |

Run the full expression suite in C#, language-specific core expression/error/side-effect cases in each supported debugger language, and all state/storage cases with collector and VS-handoff paths. Do not multiply irrelevant combinations; document a matrix showing which cases establish each dimension and interaction.

## A. Tool schemas, routing and creation

| ID | Cases and expected result |
|---|---|
| A01 | Inventory both endpoints and exact candidate. Correct explicit session reaches only that fixture; duplicate solution names and ambiguous/missing/stale/wrong-channel selectors reject or behave exactly as documented, without cross-session mutation. |
| A02 | Set before start, while running and while paused; executable line binds and returned exact name identifies the created continuing source point. Inspect `breakpoint_list`, resume, and verify N hits without user-visible stops. |
| A03 | Absolute/project-relative/solution-relative source paths where contracted; spaces/Unicode and same basename in two projects. Assert exact resolved source; invalid file/line/column cannot silently bind elsewhere. |
| A04 | Missing/empty/whitespace message, wrong JSON types, line/column zero/negative, nonexistent/nonexecutable line, blank path. Assert schema/state error or documented pending binding and later diagnostic; no orphan point on failure. |
| A05 | Group omitted, empty, whitespace, mixed case and Unicode. Test actual trim/case rules. Retain returned exact names; do not assume names are globally unique. |
| A06 | Create several points and enumerate them; repeated non-idempotent creation has a documented outcome, never silently treated as the same point. Duplicate exact-name selection is rejected if ambiguous. |

## B. Formatting and expressions

For B cases compare the application oracle, captured message, VS Debug output and errors. Use a matched native VS tracepoint in a separate deterministic run as the formatting reference; never place both at one line for this comparison.

| ID | Cases and expected result |
|---|---|
| B01 | Literal-only, one/many expressions, adjacent expressions, repeated expression, empty/interleaved literals. Exact text and intended per-expression evaluation count. |
| B02 | Escaped braces/dollar/backslash, doubled braces, nested expression braces, string/character literals containing braces, verbatim strings and comments. Supported syntax matches VS; malformed/unclosed template produces visible diagnostic without changing execution. |
| B03 | `$CALLSTACK`, `$FUNCTION`, `$ADDRESS`, `$CALLER`, `$PNAME`, `$TNAME`, `$TICK`, `$PID`, `$TID`; adjacent punctuation, escaped tokens, longer non-keyword identifiers. Verify values against stopped stack/process/thread oracle; stack formatting need not be byte-identical across engine versions. |
| B04 | Signed/unsigned/numeric bounds, decimal/floating/NaN/infinity, bool, char, enum/flags, nullable/null, Unicode strings, multiline/quotes/backslashes, arrays/indexers, collections, fields/properties, nested and generic objects. Debugger format specifiers such as hex where supported. |
| B05 | Plain `{Type}` with no custom display, custom ToString, DebuggerDisplay, DateTime, DateTimeOffset, culture-formatted value, getter/method requiring a real call. Correct usable value through collector or VS fallback; plain type is not misclassified as failure solely for lacking custom display. |
| B06 | Missing symbol and malformed C#/VB/F#/C++ expression, optimized-away/unavailable value, null dereference, throwing getter/ToString, timeout/canceled evaluation. Assert inline errors and `evaluationError` according to collector versus handed-off text contract; remaining message parts are accounted for. |
| B07 | Empty rendered value and message larger than ordinary output/page buffers (1 KiB, 64 KiB and a bounded 1 MiB stress sample). No unannounced length truncation; Unicode survives memory and JSONL round trip. |
| B08 | Non-English VS compiler/evaluator diagnostic, decimal-comma and non-English date formatting; protocol fields/numbers remain valid invariant JSON, while displayed values follow the engine/debuggee contract. |

## C. Side effects and handoff correctness

These are release-blocking correctness cases. Inspect final application counters independently, not merely message text.

| ID | Cases and expected result |
|---|---|
| C01 | `{count++}`, `{++count}`, decrement, assignment and compound assignment; language equivalents. Each intended expression executes exactly once per qualifying hit. Reads/paging/dump never execute it again. |
| C02 | Type-name-only `items[i++]`, `items[--i]`, assignment returning an object, property/indexer/method with counter. ToString probe must not reevaluate a side-effecting expression. Exercise engines with and without side-effect flag using controlled test doubles. |
| C03 | Message with side effect before a real-call-needed value, reverse order, successful parts surrounding failures, and failed evaluation after partial mutation. Whole-message fallback must not repeat any earlier mutation. If safe formatted fallback cannot be established, record explicit evaluation failure rather than silently execute twice. |
| C04 | Probe ToString itself changes state or throws. An instrumentation-only probe must not introduce unintended extra mutations. Compare against native VS behavior; distinguish expression reevaluation from ToString/display evaluation. |
| C05 | First real-call hit establishes handoff; later hits, changed message/type/value, disable/re-enable, removal/recreation and new debug generation. Cache does not return stale text or suppress needed evaluation. |
| C06 | Pending hit thread 7, incoming known thread 8: not consumed. Interleaved pending hits complete exact matching threads first. Missing-thread fallback uses documented arrival rule. Known wrong process never consumes another process's hit. Include same thread number in two processes, unknown process/thread IDs and multiple pending hits. |
| C07 | Unrelated debug messages while a hit is pending; duplicate/late messages, out-of-order events and collector-posted output from another point. No unrelated text is attributed to a tracepoint; legitimate results are not duplicated. Use event-level fault injection plus a live multi-thread run. |
| C08 | Exit/destroy before handoff message, multiple programs/processes, callback exception and delayed message after shutdown. Missing formatted message becomes explicit incomplete/error evidence; abandonment of one known process preserves others. No unhandled engine callback exception. |
| C09 | Large fallback-only batch and mixed collector/fallback points. Each application token maps to exactly one correct source/name/group/PID/TID/generation; missing/duplicate attribution fails even if total counts match. |
| C10 | R01: side-effect-free check refuses a method/getter that native VS can evaluate with real execution. Correct final value and execution count through the observer, including messages with increments before/after the call. Neither a refusal nor a classifier enum alone proves that the collector can execute it. |
| C11 | R02: same unchanged point first sees null/primitive, then real-call-needed displays and different runtime branches/types. Every hit matches the native reference without duplicate side effects; first-hit route caching cannot hide later fallback needs. |

## D. Conditions, actions, groups and dependencies

| ID | Cases and expected result |
|---|---|
| D01 | Enabled/disabled through individual and group tools; false/true/transitioning conditions and invalid condition. Captures only qualifying hits; disabled point never fires. |
| D02 | Supported hit-count modes (equal, multiple, greater than or schema equivalents), boundary counts, invalid mode/count. Independent loop oracle proves the filtered visits. |
| D03 | Group list/enable/disable/remove, empty ungrouped selection, case-insensitive matching and historical group metadata after edits. Unrelated groups and stopping breakpoints remain intact. |
| D04 | Stopping breakpoint, continuing tracepoint and colocated mixed points; same line/different columns/functions. Ambiguous collection reports `collectionError` rather than guessing ownership; normal stopping behavior remains. Removing overlap restores attributable collection. |
| D05 | Native dependency with stopping prerequisite, unmet/met/reset relationship, prerequisite disabled/deleted/renamed, failed native read and non-stopping prerequisite rejection. Assert dependency enforcement/error metadata and actual hits, not stored tags alone. |
| D06 | Legacy breakpoint action creating an eligible continuing source tracepoint, conversion to stopping and back, function-only/non-source action. Follow documented collection scope and expose unsupported/ambiguous binding. |

## E. Memory retention, selectors and cursors

Generate >1100 known records split across two groups, ungrouped points, two files and multiple lines. Include interspersed file-backed hits so session sequence contains gaps in memory.

| ID | Cases and expected result |
|---|---|
| E01 | Session-wide, exact name, group case variants, empty group, document and document+line selection. Compare full record identity/value sets to oracle; name matching follows exact-name contract. |
| E02 | Page sizes 1, default, 100, 500; sequence 0/middle/latest/ahead/negative, max 0/501, line without document, mutually exclusive scopes and blank names. Valid pages concatenate without loss/duplicates; invalid calls have no mutation. |
| E03 | Repeated read returns same immutable records; `nextSequence`, `hasMore`, retained/matching counts and omitted false flags match contract. Do not require dense sequences or reset after debug restart. |
| E04 | Empty matching scope, filtering across gaps, new hit after last page, file-only intervals and concurrent capture during paging. Cursor never moves backward or skips future matching records when reused as documented. |
| E05 | Clear by exact name/group/file/file+line and explicit all in an entirely owned session. Requires one scope; reports removed/remaining counts, leaves points enabled, preserves other scopes and sequence. |
| E06 | Old cursors after partial clear and other-group clear report conservative truncation; cursor at/after cleanup behaves as contracted. In-flight evaluation may complete after clear; identify that token rather than labeling every post-clear record a bug. |
| E07 | Remove breakpoint then read/clear historical name/group/location; metadata survives. Clearing VS Debug output does not clear retained data. |
| E08 | >ordinary default record count and long messages retained without undocumented cap; explicit cleanup returns storage to expected steady state. Intentional unbounded retention must be distinguished from leaks after cleanup. |
| E09 | Clear by exact name, by file and line, and by file alone. Each removes only its own records and keeps the points; a line without a file, or two scopes at once, is refused without removing anything. |

## F. Live JSONL file capture

Use absolute destinations on the VS machine, existing parent directories and an independent tail reader. Count records only after end/drain; never assume immediate disk completeness from memory status.

| ID | Cases and expected result |
|---|---|
| F01 | New and existing file append, empty/existing content, Unicode/spaces path; no overwrite. Each full line parses as one JSON object, UTF-8 and escaping round trip; keys use the contracted camelCase names, with no absolute `file` source field or unintended null fields. Exact name may contain source filename/location. Verify `column` matches the breakpoint's reported positive column, or is omitted when unavailable, in both memory and JSONL records. |
| F02 | Same normalized path with case/separator/dot-segment variants shares destination correctly; multiple sources preserve identities. Separate files drain independently and one slow/failed file does not wedge others. |
| F03 | File-backed hits absent from memory pages but contribute session sequence as contracted; clear does not delete/truncate file; remove leaves existing bytes intact except pending legitimate drain. |
| F04 | Live tail while running and concurrent readers during writes; complete lines become visible within measured bounds. No malformed interleaved JSON records from shared writers. |
| F05 | Relative/root-relative/drive-relative/blank path, nonexistent parent, directory-as-file, write-denied/locked file. Safe error and no unintended point creation; filesystem fault cases stay in sandbox paths. UNC/network cases only on a controlled share, otherwise explicitly blocked. |
| F06 | Midrun lock/I/O failure, bounded queue saturation (>4096 pending via controlled slow writer), disk-full simulation via injected stream. No callback disk blocking/unbounded growth; dropped/incomplete capture reported by `collectionError`. Do not fill a real system disk. |
| F07 | Natural exit, debug stop, restart rapidly into same path, VS shutdown and owned crash. Graceful paths drain/close and reopen without lost accepted records or interleaving; crash limitations are documented and never reported as guaranteed flush. |
| F08 | File failure followed by recovery/restart, concurrent flush/capture/complete and writer-drain exception. No deadlock or engine fault; status/error accurately describes remaining incomplete evidence. |

## G. Removal and memory dumps

| ID | Cases and expected result |
|---|---|
| G01 | Exact-name/group/empty-group removal, zero matches, duplicate exact name, missing/both selectors and blank name. Only intended continuing points removed; matched/removed counts verified against list and future hits. |
| G02 | Memory-only selection with new/existing dump path: append exactly snapshot-selected retained records; historical records remain in memory. Validate `dumpedRecords`, `throughSequence`, JSONL shape and future-hit cutoff. |
| G03 | Mixed group dumps only memory-backed points; file-backed sources removed without exporting their records. Entirely file-backed selection ignores dump destination and creates no extra file, subject to broker argument validation. Zero match creates no dump. |
| G04 | Dump path invalid, unwritable, same as live writer, equivalent normalized active path, concurrent dump/capture destination and concurrent dump to same path. Failure prevents removal; points/data remain usable. |
| G05 | Hits during snapshot/write/remove, cancellation before/during dump, source removed or changed while asynchronous dump pending. Establish documented snapshot/race behavior; no wrong-point deletion, corrupt line, hidden data loss or unreported partial append. Cancellation cannot imply atomic rollback unless contracted. |
| G06 | Dump twice with overlap: append semantics and snapshot cursors explain deliberate duplicate historical records; do not mistake them for collector duplicate capture. |
| G07 | R03: retained records and current selected source differ only in group-name casing. Group and exact-name removal dumps include equivalent historical groups, preserve captured spelling, and exclude genuinely different groups. Verify live removal and the focused `DumpAsync` regression; default tuple/string equality must not narrow the public case-insensitive group scope. |

## H. Lifecycle, routing and recovery

| ID | Cases and expected result |
|---|---|
| H01 | Waiting-before-debug, collecting, unavailable engine states and source errors; empty results are not proof of no hits. Status/error reflects actual capability. |
| H02 | Debug restart >=10 times; generation changes, retained history and session sequence continue. New process IDs correct; old delayed events cannot acquire new source/generation attribution. |
| H03 | Two VS sessions with identical paths/names/groups: data/clear/remove stay in explicit session. Router handoff preserves each process's memory, source configuration and cursor; router replacement is not VS-session replacement. |
| H04 | Client disconnect/reconnect and canceled read/set/remove/clear; inspect actual state before retrying mutations of uncertain outcome. No duplicate points from blind retry. |
| H05 | Solution close/reopen, VS close/relaunch, rebuilt PDB/source moved or Hot Reload source changes. Reject stale route/cursor where appropriate; inspect source mapping before collecting. VS closure resets the collection; retained cursor from an old instance must not silently describe new history. |
| H06 | Owned attached process detach/terminate, child process debugging where supported, multiple debug engines and unexpected process exit. Cleanup affects only owned targets and missing handoff messages remain explicit. |

## I. Performance, saturation and soak

Compare no point, equivalent native VS point, collector literal, collector seven primitive values, object-display/DateTimeOffset fallback, side-effect case, memory capture, one/shared/multiple file destinations. Run fixed deterministic N visits with 1 and multiple threads; record actual completed work, accepted/captured/dropped counts and all errors.

- Use >=3 repetitions per comparable profile, warmup separately, same machine/build/engine/culture and stable ambient load. Measure application throughput and wall time, hit overhead p50/p95/p99 when measurable, tool data/page latency, file-tail lag and shutdown drain time. Historical 25/40 ms examples are observations, not acceptance guarantees.
- Sweep bounded rates and message sizes (literal, 1/7/20 values, 1 KiB/64 KiB); increasing load must not silently lose data. Saturation may report explicit incomplete capture; those runs are not passed lossless captures.
- Concurrent readers with page sizes 1/100/500, periodic scope clear and dump/removal, mixed memory/file traffic and router handoffs. Verify latency/fairness and no cross-session corruption.
- Run a 4-hour bounded-growth campaign: finite batches, assert counts, remove/clear/drain between batches, resource samples every second. Separately document deliberate growing memory retention. Investigate resource growth after cleanup using the main plan's screening budgets.
- Test queue-overflow/failure deterministically with injected slow storage in automated tests; live low-rate runs cannot establish overflow safety. Graceful teardown must be bounded and responsive; preserve owned process dump only when explicitly enabled.
- Baseline/candidate comparison uses identical fixtures and harness hashes. Flag p95 regression exceeding both 20% and 10 ms or throughput loss >20% as provisional investigation thresholds; any correctness failure blocks qualification regardless of speed. Report missing baseline explicitly.

## Evidence, cleanup and final decision

Preserve source/PDB/build identities, inventory/schema, expanded case matrix, application oracle, MCP exchanges, Debug output, parsed memory/file comparisons, race-injection results, TRX, raw performance/resource samples and failure reproduction steps under the run root. Add `TRACEPOINT-REPORT.md` with passed/failed/blocked counts by section/language/engine/storage/evaluation path and every untested combination. Include a separate R01-R03 table identifying candidate/hash, failing-baseline evidence when reproduced, automated-test evidence, native-reference/live evidence, expected/actual values and counters, and final status. Do not substitute a prior candidate's test count for current regression evidence.

Stop producers, settle evaluations, remove/disable only campaign points, drain file writers, verify final counts, clear campaign memory by group/source unless preservation is requested, restore fixture edits and continue/stop only owned debuggees. Preserve files as evidence; do not delete user destinations. Confirm no test breakpoint/writer/process remains and original sessions were preserved.

Full pass requires all supported mandatory cases and interactions, independent hit/value/side-effect validation, no attribution errors or unexplained loss, valid performance evidence and verified cleanup. List unsupported capabilities and blocked prerequisites separately. Never describe unit-only handoff simulation, successful tool calls, or one happy-path language run as full live tracepoint coverage.
