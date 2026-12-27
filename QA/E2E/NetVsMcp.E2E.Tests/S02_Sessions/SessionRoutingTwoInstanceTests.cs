using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S02_Sessions;

/// <summary>Which session a call reaches. With two instances.</summary>
public sealed class SessionRoutingTwoInstanceTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Every call lands on the session named by its route.</summary>
    /// <remarks>Verified by: Unique marker file contents per fixture copy.</remarks>
    [QaCase("S02-002", "Explicit routing reaches only the named session", Priority.P0, Fixture.Multi,
        Tools = "find_in_files solution_info", VerifiedBy = typeof(CopyMarkersCheck))]
    public Task ExplicitRoutingReachesOnlyTheNamedSession() => Run(async test =>
    {
        await test.Call(
            new SolutionInfo("${run.sessionA}"),
            expect: "session A's solution (copy a)",
            check: ["ok", @"..path ~ dup\a\QaConsole.slnx"]);

        await test.Call(
            new SolutionInfo("${run.sessionB}"),
            expect: "session B's solution (copy b)",
            check: ["ok", @"..path ~ dup\b\QaConsole.slnx"]);

        await test.Call(
            new FindInFiles("qa-multi-marker", sessionId: "${run.sessionB}"),
            expect: "only session B's marker",
            check: ["ok", "$text ~ qa-multi-marker-2", "$text !~ qa-multi-marker-1"]);

        await test.Call(
            new FindInFiles("qa-multi-marker", sessionId: "${run.sessionA}"),
            expect: "only session A's marker",
            check: ["ok", "$text ~ qa-multi-marker-1", "$text !~ qa-multi-marker-2"]);
    });

    /// <summary>
    /// Explicit missing and ambiguous routes never fall back; implicit routing follows the documented active-session
    /// default.
    /// </summary>
    [QaCase("S02-003", "Ambiguous, missing and stale routes", Priority.P0, Fixture.Multi, Tools = "solution_info")]
    public Task AmbiguousMissingAndStaleRoutes() => Run(async test =>
    {
        await test.Call(
            new SolutionInfo(),
            expect: "documented implicit routing may select the active session; verify its identity against "
                + "vs_list_sessions; if no unique default exists, ambiguity must list candidates",
            check: [@"$text =~ (dup.{1,4}[ab].{1,4}QaConsole\.slnx|candidateSessionIds)"]);

        await test.Call(
            new SolutionInfo("does-not-exist"),
            expect: "unknown session error",
            check:
            [
                "err:session_routing_failed",
                "..failureReason == SessionNotFound",
                "..nextActions ~ vs_list_sessions"
            ]);

        await test.Call(
            new SolutionInfo(solutionName: "${fx.duplicateName}"),
            expect: "ambiguous duplicate name rejected, listing both candidates",
            check:
            [
                "err:session_routing_failed",
                "..candidateSessionIds ~ ${run.sessionA}",
                "..candidateSessionIds ~ ${run.sessionB}"
            ]);
    });

    /// <summary>Routing by full path disambiguates same-name solutions.</summary>
    [QaCase("S02-007", "Same-name sessions in two folders", Priority.P1, Fixture.Multi,
        Tools = "solution_info vs_list_sessions")]
    public Task SameNameSessionsInTwoFolders() => Run(async test =>
    {
        await test.Call(
            new VsListSessions(),
            expect: "both listed with distinct paths",
            check:
            [
                "ok",
                """$ has {"sessionId":"${run.sessionA}"}""",
                """$ has {"sessionId":"${run.sessionB}"}""",
                @"$.*.solution ~ dup\a",
                @"$.*.solution ~ dup\b"
            ]);

        await test.Call(
            new SolutionInfo(solutionPath: "${fx.second.solutionPath}"),
            expect: "second solution",
            check: ["ok", @"..path ~ dup\b\QaConsole.slnx"]);
    });
}
