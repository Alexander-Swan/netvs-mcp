using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>A previewed edit never overwrites what changed since.</summary>
public sealed class SafeEditConflictTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string Changed = "changed since";

    private static readonly string[] Operations = ["write", "insert", "replace"];

    [QaCase("S06-C004", "SafeEdits: reads unsaved live buffer instead of disk", Priority.P0, Fixture.Contracts,
        Tools = "document_write")]
    public Task ReadsUnsavedLiveBufferInsteadOfDisk() => Contract(async test =>
    {
        var baseline = await test.Reset();
        var unsaved = "// unsaved change\r\n" + baseline;
        await test.Write(Scratch, unsaved);
        var read = await test.Ok(new DocumentRead(Scratch));

        test.Check(
            read.GetString("source") == "live" && read.GetString("text") == unsaved,
            "Read did not return the unsaved buffer.");

        test.Check(
            SharedFile.ReadAllText(test.PathOf(Scratch)) == baseline,
            "Unsaved mutation unexpectedly changed disk.");
    });

    /// <summary>
    /// Variants: SafeEdits: approves unchanged write once, SafeEdits: approves unchanged insert once, SafeEdits:
    /// approves unchanged replace once.
    /// </summary>
    [QaCase("S06-C005", "SafeEdits: approves unchanged $operation once", Priority.P0, Fixture.Contracts,
        Tools = "edit_approve edit_list_pending edit_preview")]
    public Task ApprovesUnchangedOperationOnce() => Contract(async test =>
    {
        foreach (var operation in Operations)
        {
            var baseline = await test.Reset();

            var expected = operation switch
            {
                "insert" => "// proposed" + baseline,
                "replace" => "// proposed" + baseline[5..],
                _ => "// proposed",
            };

            var editId = await Preview(test, operation, "// proposed");

            test.Check(await test.Text() == baseline, "Preview mutated the document.");

            test.Check(
                await test.Ok(new EditApprove(editId)) is false,
                "Approval did not report an unsaved buffer edit.");

            test.Check(await test.Text() == expected, "Approved text did not match the preview.");
            test.Check(await PendingCount(test, editId) == 0, "Successful edit remained pending.");
            var again = await test.Try(new EditApprove(editId));
            test.Check(!again.Succeeded || again.Value.Get("success") is false, "An edit could be approved twice.");
            test.Check(await test.Text() == expected, "Repeated approval changed the buffer.");
        }
    });

    /// <summary>
    /// Variants: SafeEdits: rejects stale write and retains preview, SafeEdits: rejects stale insert and retains
    /// preview, SafeEdits: rejects stale replace and retains preview.
    /// </summary>
    [QaCase("S06-C006", "SafeEdits: rejects stale $operation and retains preview", Priority.P0, Fixture.Contracts,
        Tools = "document_write edit_approve edit_list_pending edit_preview edit_reject")]
    public Task RejectsStaleOperationAndRetainsPreview() => Contract(async test =>
    {
        foreach (var operation in Operations)
        {
            var baseline = await test.Reset();
            var editId = await Preview(test, operation, "replacement");
            // The selected text of a range edit is still there, but at other coordinates.
            var humanText = "// another editor changed the buffer\r\n" + baseline;
            await test.Write(Scratch, humanText);
            var decision = await test.Try(new EditApprove(editId));

            test.Check(
                !decision.Succeeded && decision.Text.Contains("changed since"),
                "Stale edit was not rejected as a conflict.");

            test.Check(await test.Text() == humanText, "Stale approval overwrote another edit.");
            test.Check(await PendingCount(test, editId) == 1, "Failed approval discarded its preview.");
            await test.Ok(new EditReject(editId));
        }
    });

    [QaCase("S06-C007", "SafeEdits: captures unsaved text as the approval baseline", Priority.P0, Fixture.Contracts,
        Tools = "document_write edit_approve edit_preview")]
    public Task CapturesUnsavedTextAsTheApprovalBaseline() => Contract(async test =>
    {
        var baseline = await test.Reset();
        var unsaved = "// unsaved baseline\r\n" + baseline;
        await test.Write(Scratch, unsaved);
        var editId = await Preview(test, "insert", "// approved");
        await test.Ok(new EditApprove(editId));

        test.Check(await test.Text() == "// approved" + unsaved, "Approval compared against disk instead of the "
            + "previewed live buffer.");
    });

    [QaCase("S06-C008", "SafeEdits: first queued edit invalidates a second overlapping preview",
        Priority.P0, Fixture.Contracts,
        Tools = "edit_approve edit_preview edit_reject")]
    public Task FirstQueuedEditInvalidatesASecondOverlappingPreview() => Contract(async test =>
    {
        await test.Reset();
        var first = await Preview(test, "write", "// first");
        var second = await Preview(test, "write", "// second");

        await test.Ok(new EditApprove(first));
        await test.Refused(new EditApprove(second), Changed, "Second preview overwrote the first edit.");
        test.Check(await test.Text() == "// first", "First approved edit was lost.");
        await test.Ok(new EditReject(second));
    });

    [QaCase("S06-C009", "SafeEdits: newly created empty file conflicts with missing-file preview",
        Priority.P0, Fixture.Contracts,
        Tools = "edit_approve edit_preview edit_reject")]
    public Task NewlyCreatedEmptyFileConflictsWithMissingFilePreview() => Contract(async test =>
    {
        var path = test.PathOf("CreatedAfterPreview.cs");
        test.Check(!File.Exists(path), "Disposable file already exists.");
        var editId = await PreviewFile(test, path, "// proposed", createIfMissing: true);

        await File.WriteAllTextAsync(path, "");

        await test.Refused(new EditApprove(editId), Changed, "New empty file was treated as a missing file.");

        test.Check(await SharedFile.ReadAllTextAsync(path) == "", "Newly created file was overwritten.");
        await test.Ok(new EditReject(editId));
    });

    [QaCase("S06-C010", "SafeEdits: deleted file is not recreated by stale approval", Priority.P0, Fixture.Contracts,
        Tools = "edit_approve edit_preview edit_reject")]
    public Task DeletedFileIsNotRecreatedByStaleApproval() => Contract(async test =>
    {
        var path = test.PathOf("DeletedAfterPreview.cs");
        await File.WriteAllTextAsync(path, "");
        var editId = await PreviewFile(test, path, "// proposed", createIfMissing: true);

        File.Delete(path);

        await test.Refused(new EditApprove(editId), Changed, "Deleted file was treated as the previewed file.");

        test.Check(!File.Exists(path), "Stale approval recreated a deleted file.");
        await test.Ok(new EditReject(editId));
    });

    [QaCase("S06-C011", "SafeEdits: unchanged missing file can be created and saved on approval",
        Priority.P0, Fixture.Contracts,
        Tools = "edit_approve edit_preview")]
    public Task UnchangedMissingFileCanBeCreatedAndSavedOnApproval() => Contract(async test =>
    {
        var path = test.PathOf("CreatedOnApproval.txt");
        test.Check(!File.Exists(path), "Disposable file already exists.");
        var editId = await PreviewFile(test, path, "created by approval", createIfMissing: true);

        test.Check(!File.Exists(path), "Preview created a file before approval.");

        test.Check(
            await test.Ok(new EditApprove(editId, saveAfterApply: true)) is true,
            "Missing file was not saved by approval.");

        test.Check(
            await SharedFile.ReadAllTextAsync(path) == "created by approval",
            "Approved new file was not saved.");
    });

    [QaCase("S06-C012", "SafeEdits: transient read failure retains an approval for retry",
        Priority.P0, Fixture.Contracts,
        Tools = "edit_approve edit_list_pending edit_preview")]
    public Task TransientReadFailureRetainsAnApprovalForRetry() => Contract(async test =>
    {
        var path = test.PathOf("LockedAfterPreview.txt");
        await File.WriteAllTextAsync(path, "baseline");
        var editId = await PreviewFile(test, path, "applied after retry");

        // Visual Studio has not opened this file, so the exclusive handle makes the validation fail before anything is
        // changed.
        using (new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            // Windows words the rest of the message in its own language.
            await test.Refused(
                new EditApprove(editId),
                path,
                "Exclusive file lock did not fail approval validation.");

            test.Check(await PendingCount(test, editId) == 1, "Read failure consumed the pending edit.");
        }

        test.Check(await SharedFile.ReadAllTextAsync(path) == "baseline", "Failed approval changed the file.");
        await test.Ok(new EditApprove(editId, saveAfterApply: true));

        test.Check(
            await SharedFile.ReadAllTextAsync(path) == "applied after retry",
            "Retained approval could not be retried after the lock was released.");
    });

    [QaCase("S06-C013", "Edits and previews keep the active document active", Priority.P1, Fixture.Contracts,
        Tools = "document_active document_open edit_approve edit_preview editor_insert")]
    public Task EditsKeepTheActiveDocumentActive() => Contract(async test =>
    {
        var previewed = test.PathOf("ClosedForPreview.txt");
        var inserted = test.PathOf("ClosedForInsert.txt");
        await File.WriteAllTextAsync(previewed, "baseline");
        await File.WriteAllTextAsync(inserted, "baseline");

        await test.Reset();
        await test.Ok(new DocumentOpen(Scratch));

        var editId = await PreviewFile(test, previewed, "previewed");
        await CheckActive("a preview in a closed file");

        await test.Ok(new EditApprove(editId));
        await CheckActive("an approved edit in a closed file");

        await test.Ok(new EditorInsert(inserted, 1, 1, "inserted "));
        await CheckActive("an insert into a closed file");

        await test.Ok(new EditorInsert(previewed, 1, 1, "inserted "));
        await CheckActive("an insert into an open file");

        async Task CheckActive(string step)
        {
            var active = await test.Try(new DocumentActive());

            test.Check(
                active.Text.Contains(Scratch, StringComparison.OrdinalIgnoreCase),
                $"After {step}, another document is active: {active.Short()}");
        }
    });

    [QaCase("S06-C016", "SafeEdits: a change by another program to an open file refuses the approval",
        Priority.P0, Fixture.Contracts,
        Tools = "document_open edit_approve edit_list_pending edit_preview")]
    public Task AChangeByAnotherProgramToAnOpenFileRefusesTheApproval() => Contract(async test =>
    {
        const string Other = "class ChangedByAnotherProgram {}\r\n";
        var path = test.PathOf(Scratch);
        await test.Reset();
        await test.Ok(new DocumentOpen(Scratch));
        var editId = await Preview(test, "insert", "// proposed");
        await File.WriteAllTextAsync(path, Other);

        var approval = await test.Try(new EditApprove(editId, saveAfterApply: true));

        test.Check(
            await SharedFile.ReadAllTextAsync(path) == Other,
            "The approval overwrote the change of another program.");

        test.Check(
            !approval.Succeeded && approval.Text.Contains(Changed, StringComparison.OrdinalIgnoreCase),
            $"The approval does not say that the document changed: {approval.Short()}");

        test.Check(await PendingCount(test, editId) == 1, "The refused approval consumed the pending edit.");

        // Visual Studio may not have noticed the change yet, but a fresh preview has to start from it.
        var fresh = await Preview(test, "insert", "// fresh\r\n");
        await test.Ok(new EditApprove(fresh, saveAfterApply: true));

        test.Check(
            await SharedFile.ReadAllTextAsync(path) == "// fresh\r\n" + Other,
            "A fresh preview did not keep the change of the other program.");
    });

    /// <summary>Previews an edit at the beginning of the scratch file.</summary>
    private static async Task<string> Preview(ContractSteps test, string operation, string text)
    {
        object place = operation switch
        {
            "insert" => new { line = 1, column = 1 },
            "replace" => new { startLine = 1, startColumn = 1, endLine = 1, endColumn = 6 },
            _ => new { },
        };

        return EditId(await test.Ok(new EditPreview(operation, Scratch, text).With(place)));
    }

    private static async Task<string> PreviewFile(
        ContractSteps test,
        string path,
        string text,
        bool createIfMissing = false) =>
        EditId(await test.Ok(new EditPreview("write", path, text, createIfMissing: createIfMissing ? true : null)));

    private static string EditId(object? preview) =>
        preview.GetString("editId")
            ?? preview.Get("pendingEdit").GetString("editId")
            ?? throw new StepFailedException("The preview has no edit ID.");

    private static async Task<int> PendingCount(
        ContractSteps test,
        string editId) =>
        (await test.Ok(new EditListPending())).Items().Count(edit => edit.GetString("editId") == editId);
}
