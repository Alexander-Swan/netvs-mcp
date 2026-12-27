using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S01_Discovery;

/// <summary>Health, help and best practices.</summary>
public sealed class DiscoveryTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Doctor and status report a healthy router on the run's channel and the owned session.</summary>
    /// <remarks>
    /// Verified by: Installed DLL hash and informational version match the candidate artifact (environment.json).
    /// </remarks>
    [QaCase("S01-001", "Health and identity", Priority.P0, Fixture.Console,
        Tools = "get_status netvs_doctor vs_ping", VerifiedBy = typeof(InstalledCandidateCheck))]
    public Task HealthAndIdentity() => Run(async test =>
    {
        await test.Call(
            new VsPing(),
            expect: "responds: the router is running at the run's /mcp endpoint",
            check: ["ok", "..isRunning == true", "..mcpEndpoint == ${run.endpoints.mcp}"]);

        await test.Call(
            new NetvsDoctor(),
            expect: "healthy; every check passed; the HTTP endpoint and registration pipe are the run's channel (the "
                + "candidate version is the initialize serverInfo recorded in environment.json)",
            check:
            [
                "ok",
                "healthy == true",
                "checks.all*.passed == true",
                """checks has {"name":"broker_http_endpoint","passed":true}""",
                "checks ~ ${run.endpoints.mcp}",
                "checks ~ ${run.pipe}"]);

        await test.Call(
            new GetStatus(),
            expect: "the routed owned session: its sessionId, Visual Studio processId and solution (get_status "
                + "returns session context without version lists)",
            check:
            [
                "ok",
                "sessionId == ${run.sessionId}",
                "processId == ${run.visualStudio.pid}",
                "solution ~ QaFull.slnx"
            ]);
    });

    /// <summary>
    /// Full and compact help list the combined catalogs of /mcp and /mcp-wu; filters narrow the result.
    /// </summary>
    /// <remarks>
    /// Verified by: Compare exact names with the union of both tools/list inventories and verify each tool's endpoint
    /// metadata.
    /// </remarks>
    [QaCase("S01-002", "Help profiles and query", Priority.P1, Fixture.None,
        Tools = "get_help", VerifiedBy = typeof(HelpInventoryCheck))]
    public Task HelpProfilesAndQuery() => Run(async test =>
    {
        await test.Call(
            new GetHelp(),
            expect: "full tool catalog across /mcp and /mcp-wu, with descriptions and each tool's endpoint",
            check:
            [
                "ok",
                "#..tools == ${run.toolCounts.mcp}+${run.toolCounts.mcpWu}",
                "..mcpEndpoint == ${run.endpoints.mcp}",
                "..tools.*.description ~ breakpoint"
            ],
            capture: ["fullHelpLength"]);

        await test.Call(
            new GetHelp(compact: true),
            expect: "compact listing: the same tools without descriptions, smaller than the full one",
            check:
            [
                "ok",
                "#..tools == ${run.toolCounts.mcp}+${run.toolCounts.mcpWu}",
                "..tools.all*.description == \"\"",
                "#$text < ${fullHelpLength}"
            ]);

        await test.Call(
            new GetHelp(query: "tracepoint"),
            expect: "only tracepoint-related tools: every listed tool names or describes tracepoints",
            check:
            [
                "ok",
                "#..tools >= 1",
                """..tools has {"name":"tracepoint_set"}""",
                "..tools.all*.description =~ (?i)tracepoint",
                "#..tools < ${run.toolCounts.mcp}"
            ]);

        await test.Call(
            new GetHelp(requiresVisualStudioSession: false),
            expect: "only session-less tools",
            check:
            [
                "ok",
                "#..tools >= 1",
                "..tools.all*.requiresVisualStudioSession == false",
                """..tools has {"name":"get_help"}"""
            ]);
    });

    /// <summary>Guides and references load; links between them resolve.</summary>
    /// <remarks>Verified by: Every reference named by an entrypoint loads.</remarks>
    [QaCase("S01-003", "Best-practices corpus entrypoints and references", Priority.P1, Fixture.None,
        Tools = "netvs_get_best_practices", VerifiedBy = typeof(GuideReferencesCheck))]
    public Task BestPracticesCorpusEntrypointsAndReferences() => Run(async test =>
    {
        await test.Call(
            new NetvsGetBestPractices(),
            expect: "lists guides",
            check: ["ok", "#..guides >= 1", """..guides has {"name":"debug-visual-studio"}"""]);

        await test.Call(
            new NetvsGetBestPractices("debug-visual-studio"),
            expect: "guide entrypoint",
            check: ["ok", "..message ~ debug-visual-studio.md", "..content ~ references/"]);

        await test.Call(
            new NetvsGetBestPractices("debug-visual-studio", "references/tracepoint-results.md"),
            expect: "reference text",
            check:
            [
                "ok",
                "..message ~ references/tracepoint-results.md",
                "..content =~ (?i)tracepoint",
                "#$text > 1000"
            ]);
    });

    /// <summary>Unknown guide and traversal are rejected without leaking files.</summary>
    [QaCase("S01-004", "Malformed guide and path traversal", Priority.P1, Fixture.None,
        Tools = "netvs_get_best_practices", VerifiedBy = typeof(NoGuideTraversalCheck))]
    public Task MalformedGuideAndPathTraversal() => Run(async test =>
    {
        await test.Call(
            new NetvsGetBestPractices("no-such-guide"),
            expect: "actionable unknown-guide error points to no-argument discovery; it need not embed the entire "
                + "guide list",
            check: ["err", "$text ~ no-such-guide", "$text ~ Call without arguments"]);

        await test.Call(
            new NetvsGetBestPractices("debug-visual-studio", "../../AGENTS.md"),
            expect: "rejected without the file's contents",
            check: ["err", "$text ~ ../../AGENTS.md", "$text !~ # Agent", "..content !exists"]);
    });

    /// <summary>
    /// Session tools fail with actionable guidance when no registered session matches the route; they never fall back
    /// to another session. (The broker is hosted by Visual Studio, so 'no VS at all' is not a reachable state.)
    /// </summary>
    [QaCase("S01-005", "Session tools with no matching session", Priority.P1, Fixture.None,
        Tools = "solution_info vs_list_sessions")]
    public Task SessionToolsWithNoMatchingSession() => Run(async test =>
    {
        await test.Call(
            new VsListSessions(),
            expect: "the owned session only; nothing matches the routes below",
            check: ["ok", """$ has {"sessionId":"${run.sessionId}"}""", "$.*.sessionId !~ vs-0"]);

        await test.Call(
            new SolutionInfo("vs-0"),
            expect: "no-session error naming vs_list_sessions, with the candidates",
            check:
            [
                "err:session_routing_failed",
                "..nextActions ~ vs_list_sessions",
                "..candidateSessionIds ~ ${run.sessionId}"
            ]);

        await test.Call(
            new SolutionInfo(solutionPath: "${run.root}/fixtures/NoSuchSolution.slnx"),
            expect: "no-session error for an unknown path",
            check: ["err:session_routing_failed", "..nextActions ~ vs_list_sessions"]);
    });
}
