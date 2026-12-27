using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S02_Sessions;

/// <summary>Which session a call reaches.</summary>
public sealed class SessionRoutingTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Session data identifies the owned fixture by PID and solution path.</summary>
    /// <remarks>Verified by: Compare with the OS process list.</remarks>
    [QaCase("S02-001", "List, get and select a session", Priority.P0, Fixture.Console,
        Tools = "vs_get_session vs_list_sessions vs_select_session", VerifiedBy = typeof(SessionIdentityCheck))]
    public Task ListGetAndSelectASession() => Run(async test =>
    {
        await test.Call(
            new VsListSessions(),
            expect: "owned fixture session with solution path and PID",
            check:
            [
                "ok",
                """$ has {"sessionId":"${run.sessionId}","processId":${run.visualStudio.pid}}""",
                "$.*.solution ~ QaFull.slnx"
            ]);

        await test.Call(
            new VsGetSession("${run.sessionId}"),
            expect: "same session when routed explicitly",
            check:
            [
                "ok",
                "session.sessionId == ${run.sessionId}",
                "session.processId == ${run.visualStudio.pid}",
                "health == Connected"
            ]);

        await test.Call(
            new VsSelectSession("${run.sessionId}"),
            expect: "selection acknowledged",
            check: ["ok", "$ == true"]);
    });
}
