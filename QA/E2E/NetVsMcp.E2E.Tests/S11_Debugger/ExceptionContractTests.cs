using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S11_Debugger;

/// <summary>Exception stops and settings. In the contract solution.</summary>
public sealed class ExceptionContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S11-C001", "Exception: exact pause evidence source location and invalidation",
        Priority.P0, Fixture.Contracts,
        Tools = "breakpoint_group_remove breakpoint_set build_solution debug_continue debug_exception debug_start "
            + "debug_stop debug_wait_for_break document_write exception_settings_get exception_settings_set")]
    public Task ExactPauseEvidenceSourceLocationAndInvalidation() => Contract(async test =>
    {
        const string Exception = "System.InvalidOperationException";

        const string Source = """
            using System;
            internal static class Program
            {
                static void Main()
                {
                    try { ThrowControlledException(); }
                    catch (InvalidOperationException) { }
                    Console.WriteLine("recovered"); // AFTER_EXCEPTION
                }
                static void ThrowControlledException()
                {
                    throw new InvalidOperationException("Controlled exception evidence");
                }
            }
            """;

        var path = test.PathOf("Program.cs");

        test.Check(
            (await test.Ok(new ExceptionSettingsGet(Exception))).Get(Exception) is not null,
            "Exact exception setting was not available for reversible fixture setup.");

        await test.Write(path, Source, save: true);
        await test.Build("Exception fixture did not build.");
        await test.Ok(new BreakpointSet(path, LineOf(Source, "AFTER_EXCEPTION"), groupName: test.Group));

        test.Check(
            await test.Ok(new ExceptionSettingsSet(Exception, breakOnThrown: true)) is true,
            "Could not enable controlled first-chance break.");

        await test.Ok(new DebugStart());
        var pause = await test.WaitForBreak();

        test.Check(
            pause.GetString("mode") == "dbgBreakMode" && pause.GetString("breakReason") == "exception",
            "Controlled throw did not produce an exception pause.");

        var inspection = new DebugException(pause.RequiredText("stopId"), pause.RequiredNumber("generation"));
        var evidence = await test.Ok(inspection);
        var thrown = evidence.Get("exception");

        test.Check(
            evidence.GetString("evidenceStatus") == "captured"
                && thrown.GetString("typeName")?.Contains("InvalidOperationException") == true,
            "No exact exception notification was captured.");

        test.Check(
            thrown.GetString("message") == "Controlled exception evidence",
            "Raw exception message was not preserved.");

        if (!JsonValue.Text(thrown.Get("processingState")).Contains("EXCEPTION_CODE_SUPPORTED"))
        {
            test.Check(thrown.Get("code") is null, "An unsupported exception code was substituted with zero.");
        }

        test.Check(
            thrown.Get("handled") is null && thrown.GetString("notificationKind") == "thrown",
            "First-chance evidence guessed future handling.");

        var throwLine = LineOf(Source, "throw new InvalidOperationException");

        test.Check(
            evidence.Get("location").GetString("location")?.StartsWith($"Program.cs:{throwLine}:") == true,
            "Throwing thread source evidence does not match the controlled managed throw.");

        await test.Ok(new DebugContinue());
        var next = await test.WaitForBreak();

        test.Check(
            next.GetString("mode") == "dbgBreakMode" && next.GetString("breakReason") == "breakpoint",
            "Recovery breakpoint was not reached.");

        var ordinary =
            await test.Ok(new DebugException(next.RequiredText("stopId"), next.RequiredNumber("generation")));

        test.Check(
            ordinary.GetString("evidenceStatus") == "noException" && ordinary.Get("exception") is null,
            "Previous exception leaked into an ordinary pause.");

        var stale = await test.Try(inspection);

        test.Check(
            !stale.Succeeded && stale.ErrorCode == "stale_debugger_context",
            "Exception inspection accepted a stale pause.");
    });
}
