using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S03_Status;

/// <summary>Status, logs, usage counters and capabilities.</summary>
public sealed class StatusTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>No lost or duplicated counts.</summary>
    [QaCase("S03-DT01", "Usage counters are exact under concurrent calls", Priority.P1, Fixture.Console,
        Tools = "vs_get_usage_summary vs_ping", VerifiedBy = typeof(StoredCountsCheck))]
    public Task UsageCountersAreExactUnderConcurrentCalls() => Run(async test =>
    {
        await test.Call(
            new VsGetUsageSummary(groupBy: "tool", toolName: "vs_ping"),
            check: ["ok", "#..rows <= 1"],
            capture: ["before", "before=..callCount"]);

        await test.CallConcurrently("vs_ping", calls: 200, clients: 8, check: ["ok", "calls == 200", "ok == 200"]);

        await test.Call(
            new VsGetUsageSummary(groupBy: "tool", toolName: "vs_ping"),
            expect: "before + 200",
            check: ["ok", "#..rows == 1", "..callCount == ${before}+200"]);
    });

    /// <summary>Snapshot matches the IDE state set up beforehand.</summary>
    /// <remarks>Verified by: Open a known document and selection first.</remarks>
    [QaCase("S03-001", "Status and context snapshot", Priority.P0, Fixture.Console,
        Tools = "vs_context_snapshot vs_get_status", VerifiedBy = typeof(ActiveDocumentCheck))]
    public Task StatusAndContextSnapshot() => Run(async test =>
    {
        await test.Call(
            new VsGetStatus(),
            expect: "solution, mode, build state",
            check:
            [
                "ok",
                "..isRunning == true",
                "..version exists",
                "value.sessions.*.session.sessionId == ${run.sessionId}",
                "..sessions ~ QaFull.slnx"
            ]);

        await test.Call(
            new VsContextSnapshot(),
            expect: "active document, selection, debugger state",
            check:
            [
                "ok",
                "solution == QaFull.slnx",
                "debugger.mode == dbgDesignMode",
                "sessionId == ${run.sessionId}"
            ]);
    });

    /// <summary>Respects size limits and level filter.</summary>
    /// <remarks>Verified by: Compare with the log file on disk.</remarks>
    [QaCase("S03-004", "Logs with level filter", Priority.P1, Fixture.Console,
        Tools = "vs_get_logs", VerifiedBy = typeof(LogLinesCheck))]
    public Task LogsWithLevelFilter() => Run(async test =>
    {
        await test.Call(
            new VsGetLogs(maxFiles: 1, maxCharsPerFile: 4000, "Warning"),
            expect: "bounded, filtered text",
            check: ["ok", "#$ == 1", "$.[0].text exists", "#$.[0].text <= 4000", "$.[0].path ~ NetVsMcp"]);
    });

    /// <summary>Counts increase by the calls made during the case.</summary>
    /// <remarks>Verified by: Call vs_ping N times, compare delta.</remarks>
    [QaCase("S03-005", "Usage summary groupings", Priority.P1, Fixture.Console,
        Tools = "vs_get_usage_summary", VerifiedBy = typeof(UsageCountsCheck))]
    public Task UsageSummaryGroupings() => Run(async test =>
    {
        await test.Call(
            new VsGetUsageSummary(groupBy: "tool", includeFailures: true),
            expect: "counts per tool",
            check:
            [
                "ok",
                "..groupBy == tool",
                "#..rows >= 1",
                "..rows.all*.toolName exists",
                "..rows.all*.callCount >= 1"
            ]);

        await test.Call(
            new VsGetUsageSummary(toolName: "vs_ping"),
            expect: "single tool",
            check:
            [
                "ok",
                "#..rows >= 1",
                "..rows.all*.callCount >= 1",
                "..rows.all*.bucket exists",
                "..rows.all*.toolName !exists"
            ]);

        await test.Call(
            new VsGetUsageSummary("2099-01-01"),
            expect: "empty future range",
            check: ["ok", "..fromDate == 2099-01-01", "#..rows == 0"]);
    });
}
