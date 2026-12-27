using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S16_Dialogs;

/// <summary>Listing and answering dialogs.</summary>
public sealed class DialogTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>
    /// Ids stay stable while the dialog is open; the chosen button is pressed; the pending command's outcome is
    /// recoverable.
    /// </summary>
    [DependsOnLanguage]
    [QaCase("S16-001", "List and respond to a VS dialog", Priority.P0, Fixture.Console,
        Tools = "debug_status dialog_list dialog_respond execute_command")]
    public Task ListAndRespondToAVSDialog() => Run(async test =>
    {
        await test.Call(
            new DialogList(),
            expect: "[] (no supported dialog is open before the case starts)",
            check: ["ok", "$ == []"]);

        await test.Call(
            new ExecuteCommand("File.OpenFile"),
            expect: "error code dialog_blocked within a few seconds; metadata has dialogs (the Open File dialog: "
                + "title, dialogId, buttons with buttonId/name/isEnabled) and an operationId; the message says not to "
                + "issue the command again",
            check: ["err:dialog_blocked", "..dialogs exists", "..operationId exists"],
            capture:
            [
                "operationId",
                "dialogId",
                "cancelButtonId",
                "dialogId=..dialogs.[0].dialogId",
                "cancelButtonId=..dialogs.[0].buttons.[?name=Cancel].buttonId",
                "operationId=..operationId"
            ]);

        await test.Call(
            new DialogList(),
            expect: "the same dialog with the same dialogId and button ids as the dialog_blocked metadata",
            check:
            [
                "ok",
                "$.[0].dialogId == ${dialogId}",
                "$.[0].buttons.[?name=Cancel].buttonId == ${cancelButtonId}"
            ]);

        await test.Call(
            new DialogList(),
            expect: "same ids again on repeat",
            check:
            [
                "ok",
                "$.[0].dialogId == ${dialogId}",
                "$.[0].buttons.[?name=Cancel].buttonId == ${cancelButtonId}"
            ]);

        await test.Call(
            new DialogRespond("${dialogId}", "${cancelButtonId}"),
            expect: "success: the click was sent",
            check: ["ok", "$ == true"]);

        await test.Call(
            new DialogList(),
            expect: "[]: the dialog closed",
            check: ["ok", "$ == []", "poll:5"]);

        await test.Call(
            new DebugStatus(operationId: "${operationId}"),
            expect: "the original execute_command operation is complete; its outcome is reported",
            check: ["ok", "operation.status == completed", "operation.result exists"]);
    });

    /// <summary>No dialog is closed by a stale or consumed id.</summary>
    [QaCase("S16-002", "Stale or wrong dialog ids", Priority.P1, Fixture.Console,
        Tools = "debug_status dialog_list dialog_respond execute_command")]
    public Task StaleOrWrongDialogIds() => Run(async test =>
    {
        await test.Call(
            new DialogList(),
            expect: "[] (no supported dialog is open before the case starts)",
            check: ["ok", "$ == []"]);

        await test.Call(
            new ExecuteCommand("File.OpenFile"),
            expect: "error code dialog_blocked within a few seconds; metadata has dialogs (the Open File dialog: "
                + "title, dialogId, buttons with buttonId/name/isEnabled) and an operationId; the message says not to "
                + "issue the command again",
            check: ["err:dialog_blocked", "..dialogs exists", "..operationId exists"],
            capture:
            [
                "operationId",
                "dialogId",
                "cancelButtonId",
                "dialogId=..dialogs.[0].dialogId",
                "cancelButtonId=..dialogs.[0].buttons.[?name=Cancel].buttonId",
                "operationId=..operationId"
            ]);

        await test.Call(
            new DialogRespond("stale", "1"),
            expect: "rejected: unknown dialogId",
            check: ["err:invalid_request", "$text ~ Unknown or already-used dialog"]);

        await test.Call(
            new DialogList(),
            expect: "the Open File dialog is still open with the same dialogId",
            check: ["ok", "$.[0].dialogId == ${dialogId}"]);

        await test.Call(
            new DialogRespond("${dialogId}", "${cancelButtonId}"),
            expect: "success",
            check: ["ok", "$ == true"]);

        await test.Call(
            new DialogRespond("${dialogId}", "${cancelButtonId}"),
            expect: "rejected: a response attempt consumed the id and the dialog is gone",
            check: ["err:invalid_request", "$text ~ Unknown or already-used dialog"]);

        await test.Call(
            new DebugStatus(operationId: "${operationId}"),
            expect: "settle the exact original File.OpenFile operation before cleanup; never replay it",
            check:
            [
                "ok",
                "operation.operationId == ${operationId}",
                "operation.status == completed",
                "operation.result.commandName == File.OpenFile"
            ]);
    });

    /// <summary>
    /// Modal state is reported with recoverable ids and the pending operation; after the response VS works normally.
    /// </summary>
    [DependsOnLanguage]
    [QaCase("S16-003", "Blocked operation recovers after the dialog", Priority.P1, Fixture.Console,
        Tools = "debug_status dialog_list dialog_respond execute_command solution_info")]
    public Task BlockedOperationRecoversAfterTheDialog() => Run(async test =>
    {
        await test.Call(
            new DialogList(),
            expect: "[] (no supported dialog is open before the case starts)",
            check: ["ok", "$ == []"]);

        await test.Call(
            new ExecuteCommand("File.OpenFile"),
            expect: "error code dialog_blocked within a few seconds; metadata has dialogs (the Open File dialog: "
                + "title, dialogId, buttons with buttonId/name/isEnabled) and an operationId; the message says not to "
                + "issue the command again",
            check: ["err:dialog_blocked", "..dialogs exists", "..operationId exists"],
            capture:
            [
                "operationId",
                "dialogId",
                "cancelButtonId",
                "dialogId=..dialogs.[0].dialogId",
                "cancelButtonId=..dialogs.[0].buttons.[?name=Cancel].buttonId",
                "operationId=..operationId"
            ]);

        await test.Call(
            new DialogRespond("${dialogId}", "${cancelButtonId}"),
            expect: "success",
            check: ["ok", "$ == true"]);

        await test.Call(
            new DebugStatus(operationId: "${operationId}"),
            expect: "operation complete: execute_command's original result, not a replay",
            check: ["ok", "operation.status == completed", "operation.result.commandName == File.OpenFile"]);

        await test.Call(
            new SolutionInfo(),
            expect: "works: the open solution answers with no dialog_blocked error",
            check: ["ok", "..isOpen == true", "$text !~ dialog_blocked"]);

        await test.Call(
            new DialogList(),
            expect: "[]",
            check: ["ok", "$ == []"]);
    });

    /// <summary>Ids are stable while the dialog is open, across internal listings.</summary>
    /// <remarks>Verified by: dialog_list.</remarks>
    [QaCase("REG-021", "Dialog ids stay stable", Priority.P0, Fixture.Console,
        Tools = "debug_status dialog_list dialog_respond execute_command", VerifiedBy = typeof(NoDialogLeftCheck),
        Suite = "S16")]
    public Task DialogIdsStayStable() => Run(async test =>
    {
        await test.Call(
            new DialogList(),
            expect: "[] (no supported dialog is open before the case starts)",
            check: ["ok", "$ == []"]);

        await test.Call(
            new ExecuteCommand("File.OpenFile"),
            expect: "error code dialog_blocked within a few seconds; metadata has dialogs (the Open File dialog: "
                + "title, dialogId, buttons with buttonId/name/isEnabled) and an operationId; the message says not to "
                + "issue the command again",
            check: ["err:dialog_blocked", "..dialogs exists", "..operationId exists"],
            capture:
            [
                "operationId",
                "dialogId",
                "cancelButtonId",
                "dialogId=..dialogs.[0].dialogId",
                "cancelButtonId=..dialogs.[0].buttons.[?name=Cancel].buttonId",
                "operationId=..operationId"
            ]);

        await test.Call(
            new DialogList(),
            expect: "the dialog_blocked dialogId and button ids",
            check:
            [
                "ok",
                "$.[0].dialogId == ${dialogId}",
                "$.[0].buttons.[?name=Cancel].buttonId == ${cancelButtonId}"
            ]);

        await test.Call(
            new DebugStatus(),
            expect: "dbgModalBlock with the same dialog ids (an internal listing)",
            check: ["ok", "mode == dbgModalBlock", "$text ~ ${dialogId}"]);

        await test.Call(
            new DialogList(),
            expect: "still the same ids",
            check: ["ok", "$.[0].dialogId == ${dialogId}"]);

        await test.Call(
            new DialogRespond("${dialogId}", "${cancelButtonId}"),
            expect: "success",
            check: ["ok", "$ == true"]);
    });
}
