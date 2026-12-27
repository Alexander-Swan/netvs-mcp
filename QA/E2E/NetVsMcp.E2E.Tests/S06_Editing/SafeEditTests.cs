using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>Previewed edits: approve, reject and repeat.</summary>
public sealed class SafeEditTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Only the approved change is in the buffer.</summary>
    /// <remarks>Verified by: document_read and disk unchanged until save.</remarks>
    [QaCase("S06-003", "Safe edit preview, approve", Priority.P0, Fixture.Console,
        Tools = "edit_approve edit_list_pending edit_preview", VerifiedBy = typeof(EditBufferCheck))]
    public Task SafeEditPreviewApprove() => Run(async test =>
    {
        await test.Call(
            new EditPreview(
                "replace",
                "${fx.program}",
                "// qa\n",
                startLine: "${fx.editLine}",
                startColumn: 1,
                endLine: "${fx.editLine}",
                endColumn: 1),
            expect: "pending edit",
            check: ["ok", "editId =~ ^edit-", "path == ${fx.program}", "start == ${fx.editLine}:1"],
            capture: ["editId"]);

        await test.Call(
            new EditListPending(),
            expect: "contains editId",
            check: ["ok", """$ has {"editId":"${editId}"}"""]);

        await test.Call(
            new EditApprove("${editId}", saveAfterApply: false),
            expect: "applied",
            check: ["ok", "$ == false"]);
    });

    /// <summary>Buffer and disk unchanged.</summary>
    /// <remarks>Verified by: Hash before/after.</remarks>
    [QaCase("S06-004", "Safe edit reject leaves bytes untouched", Priority.P0, Fixture.Console,
        Tools = "edit_list_pending edit_preview edit_reject", VerifiedBy = typeof(FilesUnchangedCheck))]
    public Task SafeEditRejectLeavesBytesUntouched() => Run(async test =>
    {
        await test.Call(
            new EditPreview("insert", "${fx.program}", "// reject me\n", line: 1, column: 1),
            expect: "pending",
            check: ["ok", "editId =~ ^edit-"],
            capture: ["editId"]);

        await test.Call(
            new EditReject("${editId}"),
            expect: "rejected",
            check: ["ok", "$ == true"]);

        await test.Call(
            new EditListPending(),
            expect: "empty",
            check: ["ok", "#$ == 0"]);
    });

    /// <summary>
    /// Stale previews never apply and remain pending until explicitly rejected; duplicate successful approval is tested
    /// separately by the executable safe-edit cases.
    /// </summary>
    /// <remarks>
    /// Verified by: Compare the live buffer and disk with their pre-preview baselines and inspect pending IDs.
    /// </remarks>
    [QaCase("S06-005", "Stale and duplicate approvals", Priority.P0, Fixture.Console,
        Tools = "document_read edit_approve edit_list_pending edit_preview edit_reject editor_insert",
        VerifiedBy = typeof(EditBufferCheck))]
    public Task StaleAndDuplicateApprovals() => Run(async test =>
    {
        await test.Call(
            new EditPreview("insert", "${fx.program}", "// x\n", line: 1, column: 1),
            check: ["ok", "editId =~ ^edit-"],
            capture: ["editId"]);

        await test.Call(
            new EditorInsert("${fx.program}", line: 1, column: 1, "// concurrent\n"),
            expect: "source changed after preview",
            check: ["ok"]);

        await test.Call(
            new EditApprove("${editId}"),
            expect: "stale-version rejection",
            check: ["err", "applied == false", "$text =~ (?i)(stale|changed|version)"]);

        await test.Call(
            new EditApprove("${editId}"),
            expect: "same stale-version rejection: an unsuccessful approval does not consume the preview",
            check: ["err", "applied == false", "$text =~ (?i)(stale|changed|version)"]);

        await test.Call(
            new EditListPending(),
            expect: "exactly one pending entry with editId; neither failed approval consumed it",
            check: ["ok", "#$ == 1", "$.[0].editId == ${editId}"]);

        await test.Call(
            new DocumentRead("${fx.program}"),
            expect: "contains the concurrent edit and no proposed // x line",
            check: ["ok", @"text =~ ^// concurrent\n", "text !~ // x\n"]);

        await test.Call(
            new EditReject("${editId}"),
            expect: "the retained preview is explicitly rejected",
            check: ["ok", "$ == true"]);
    });
}
