# S14 Tracepoints — performance and reliability cases

Creation, formatting, side effects and VS hand-off, retention, files, dumps, lifecycle.

3 cases. The C# tests in `QA/E2E/NetVsMcp.E2E.Tests` carry them out.

| ID | Title | Priority | Type | Fixture |
|---|---|---|---|---|
| [S14-I01](#s14-i01--overhead-per-hit-vs-native-vs) | Overhead per hit vs native VS | P1 | perf | FX-TP |
| [S14-I02](#s14-i02--rate-and-message-size-sweep) | Rate and message-size sweep | P2 | perf | FX-TP |
| [S14-I03](#s14-i03--four-hour-bounded-growth) | Four-hour bounded growth | P2 | perf | FX-TP |

### S14-I01 — Overhead per hit vs native VS

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P1 |
| Type | perf |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | automated-unit |
| Related | ../specifications/tracepoint-matrix.md#I01 |

**Procedure**

1. FX-TP, fixed N=10,000 visits, 1 and 4 threads, 3 repetitions each: no point; native VS tracepoint; collector literal; collector 7 primitives; DateTimeOffset hand-off; side-effect message; memory vs one file vs shared file.
2. Record wall time, per-hit overhead p50/p95/p99, captured/dropped counts and errors in perf/tracepoints.jsonl.

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section I row I01.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

### S14-I02 — Rate and message-size sweep

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P2 |
| Type | perf |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | automated-unit |
| Related | ../specifications/tracepoint-matrix.md#I02 |

**Procedure**

1. Sweep hit rates and message sizes (literal, 1/7/20 values, 1 KiB, 64 KiB) with concurrent readers (page 1/100/500), periodic clear and dump.
2. Pass: no silent loss; saturation is reported as incomplete capture.

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section I row I02.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.

### S14-I03 — Four-hour bounded growth

| Field | Value |
|---|---|
| Area | Performance and reliability |
| Priority | P2 |
| Type | perf |
| Endpoint | /mcp |
| Fixture | FX-TP |
| Languages / cultures | csharp |
| Execution | automated-unit |
| Related | ../specifications/tracepoint-matrix.md#I03 |

**Procedure**

1. Four hours of finite batches with count assertions, remove/clear/drain between batches, resource samples every second.
2. Pass: growth within the soak budgets after cleanup; deliberate retention accounted for separately.

**Expected result**: As specified in ../specifications/tracepoint-matrix.md section I row I03.

**Independent oracle**: The program's oracle file (counters, tokens per visit and thread); never the collector's own records.
