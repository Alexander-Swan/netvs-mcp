using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>Changing files that are read-only on disk. In the contract solution.</summary>
public sealed class ReadOnlyFileContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S06-C018", "Edits: a read-only file is not changed when its dialog is cancelled", Priority.P1,
        Fixture.Contracts,
        Tools = "debug_status dialog_respond document_close document_save document_write editor_insert "
            + "editor_replace project_add_reference rename_symbol_apply")]
    public Task AReadOnlyFileIsNotChangedWhenItsDialogIsCancelled() => Contract(async test =>
    {
        RequireEnglish(test);
        const string Project = "NoSymbols/NoSymbolsFixture.csproj";

        var attempts = new (string File, ToolCall Change)[]
        {
            (Scratch, new EditorInsert(Scratch, 1, 1, "// edit\r\n", saveAfterEdit: true)),
            (Scratch, new EditorReplace(Scratch, 1, 1, 1, 2, "x", saveAfterEdit: true)),
            (Scratch, new DocumentWrite(Scratch, "class Other {}\r\n", saveAfterWrite: true)),
            (Scratch, new DocumentSave(Scratch)),
            (Scratch, new DocumentClose(Scratch, "Save")),
            (Scratch, new RenameSymbolApply(Scratch, 1, 7, "Renamed")),
            (Project, new ProjectAddReference("NoSymbolsFixture", "System.Xml", "assembly")),
        };

        var wrong = new List<string>();

        foreach (var (file, change) in attempts)
        {
            await test.Reset();
            await test.Ok(new DocumentClose(Scratch, "Save"));
            var path = test.PathOf(file);
            var before = await SharedFile.ReadAllTextAsync(path);

            if (change is DocumentSave or DocumentClose)
            {
                await test.Ok(new EditorInsert(Scratch, 1, 1, "// unsaved\r\n"));
            }

            File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);

            try
            {
                var (success, message) = await CancelAsync(test, change);

                if (await SharedFile.ReadAllTextAsync(path) != before)
                {
                    wrong.Add($"{change.Tool} changed the file.");
                }

                if (success)
                {
                    wrong.Add($"{change.Tool} reports success.");
                }

                // Only these tools know that the file is the reason. The others pass on what Visual Studio reports.
                if (change is EditorInsert or EditorReplace or DocumentWrite or DocumentSave or DocumentClose
                    && !message.Contains("is read-only"))
                {
                    wrong.Add($"{change.Tool} does not say that the file is read-only: {message}");
                }
            }
            finally
            {
                File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
                await test.Try(new DocumentClose(Scratch, "Discard", allowDirtyDiscard: true));
            }
        }

        test.Check(wrong.Count == 0, string.Join(" ", wrong));
    });

    [QaCase("S06-C019", "SafeEdits: an approved edit whose save is cancelled counts as applied", Priority.P1,
        Fixture.Contracts,
        Tools = "debug_status dialog_respond document_close document_read edit_approve edit_list_pending "
            + "edit_preview editor_insert")]
    public Task AnApprovedEditWhoseSaveIsCancelledCountsAsApplied() => Contract(async test =>
    {
        RequireEnglish(test);
        var baseline = await test.Reset();
        await test.Ok(new DocumentClose(Scratch, "Save"));

        // A document with unsaved changes accepts more of them without a dialog, so that only the save asks.
        await test.Ok(new EditorInsert(Scratch, 1, 1, "// unsaved\r\n"));
        await test.Ok(new EditPreview("insert", Scratch, "// approved\r\n").With(new { line = 1, column = 1 }));
        var path = test.PathOf(Scratch);
        File.SetAttributes(path, File.GetAttributes(path) | FileAttributes.ReadOnly);

        try
        {
            var editId = (await test.Ok(new EditListPending())).Items().Single().RequiredText("editId");
            var (success, message) = await CancelAsync(test, new EditApprove(editId, saveAfterApply: true));

            test.Check(
                !success && message.Contains("is read-only") && message.Contains("\"applied\":true"),
                $"The reply does not say that the edit is applied but not saved: {message}");

            test.Check(
                await test.Text() == "// approved\r\n// unsaved\r\n" + baseline,
                "The document does not have the approved edit once.");

            var pending = (await test.Ok(new EditListPending())).Items();
            test.Check(pending.Count == 0, $"The applied edit is still pending: {Json.Write(pending)}");
        }
        finally
        {
            File.SetAttributes(path, File.GetAttributes(path) & ~FileAttributes.ReadOnly);
            await test.Try(new DocumentClose(Scratch, "Discard", allowDirtyDiscard: true));
        }
    });

    /// <summary>Makes the change and cancels every dialog it opens. Returns how it then ends.</summary>
    private static async Task<(bool Success, string Message)> CancelAsync(ContractSteps test, ToolCall change)
    {
        var reply = await test.Try(change);

        if (reply.ErrorCode != "dialog_blocked")
        {
            return (reply.Succeeded, Json.Write(reply.Json));
        }

        var operationId = reply.Json.Get("metadata").RequiredText("operationId");

        var operation = await test.WaitFor(
            $"the end of {change.Tool}",
            async () =>
            {
                var status = (await test.Try(new DebugStatus(operationId: operationId))).Value;

                foreach (var dialog in status.Items("dialogs"))
                {
                    var cancel = dialog.Items("buttons").First(button => button.GetString("name") == "Cancel");
                    await test.Ok(new DialogRespond(dialog.RequiredText("dialogId"), cancel.RequiredText("buttonId")));
                }

                return status.Get("operation") is { } found && found.GetString("status") is not (null or "running")
                    ? found
                    : null;
            },
            seconds: 30);

        return (operation.GetString("status") == "completed", Json.Write(operation));
    }
}
