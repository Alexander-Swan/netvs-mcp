using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S16_Dialogs;

/// <summary>What happened to the operation a dialog blocked.</summary>
public sealed class BlockedOperationTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S16-C001", "ModalRecovery: cancel File Open and inspect the original operation",
        Priority.P0, Fixture.Contracts,
        Tools = "debug_snapshot debug_status debug_wait_for_break dialog_respond execute_command")]
    public Task CancelFileOpenAndInspectTheOriginalOperation() => Contract(async test =>
    {
        RequireEnglish(test);
        var blocked = await test.Try(new ExecuteCommand("File.OpenFile"));

        test.Check(
            !blocked.Succeeded && blocked.ErrorCode == "dialog_blocked",
            "File.OpenFile did not report its modal dialog.");

        var operationId = blocked.Json.Get("metadata").GetString("operationId");
        test.Check(!string.IsNullOrWhiteSpace(operationId), "Blocked command has no retained operation ID.");
        // These reads must see the dialog, so nothing may answer it before the case does.
        var state = (await test.Try(new DebugStatus(operationId: operationId))).Value;
        test.Check(state.GetString("mode") == "dbgModalBlock", "Debugger status did not expose modal blocking.");

        foreach (var tool in new[] { "debug_snapshot", "debug_wait_for_break" })
        {
            var snapshot =
                (await test.Try(
                    tool,
                    new { include = new[] { "modules" }, moduleOptions = new { name = "LiveFixture.dll" } })).Value;

            test.Check(
                snapshot.Get("state").GetString("mode") == "dbgModalBlock" && snapshot.Get("modules") is null,
                "Modal snapshot attempted module inspection or lost modal state.");
        }

        // The snapshots looked for dialogs again; take the current IDs.
        state = (await test.Try(new DebugStatus(operationId: operationId))).Value;

        var choice = state.Items("dialogs")
            .SelectMany(dialog => dialog.Items("buttons")
                .Where(button => button.Get("isEnabled") is not false)
                .Where(button => button.GetString("name")?.Replace("&", "") == "Cancel")
                .Select(button => new DialogRespond(dialog.RequiredText("dialogId"), button.RequiredText("buttonId"))))
            .FirstOrDefault();

        test.Check(
            choice is not null,
            "No enabled Cancel button was exposed. This suite currently requires English VS dialog labels.");

        await test.Ok(choice!);

        var completed = await test.WaitFor(
            "original File.OpenFile operation outcome",
            async () =>
                (await test.Try(new DebugStatus(operationId: operationId))).Value is var status
                    && status.Get("operation").GetString("status") is not (null or "running")
                    && status.GetString("mode") != "dbgModalBlock"
                    ? status
                    : null,
            seconds: 30);

        var operation = completed.Get("operation");
        test.Check(operation.GetString("operationId") == operationId, "Status returned a different operation.");
        var payload = operation.Get("result");

        test.Check(
            payload.GetString("commandName") == "File.OpenFile",
            "Retained result is not the original IDE command payload.");

        // Some versions of Visual Studio report Cancel as a failed command. The retained operation has to agree with it
        // either way.
        var succeeded = payload.Get("success") is not false;

        test.Check(
            operation.GetString("status") == (succeeded ? "completed" : "failed")
                && operation.Get("success") is not false == succeeded,
            "Retained operation state disagrees with the command result.");

        test.Check(completed.GetString("mode") == "dbgDesignMode", "Fixture did not return to design mode.");
    });
}
