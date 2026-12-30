using NetVsMcp.E2E.Infrastructure.Tools;
using static NetVsMcp.E2E.Infrastructure.Steps.ContractSteps;

namespace NetVsMcp.E2E.Tests.S06_Editing;

/// <summary>Conflicts and recovery of code actions.</summary>
public sealed class CodeActionRecoveryTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S06-C001", "Actions: multi-document preview conflict apply and owned recovery",
        Priority.P0, Fixture.Contracts,
        Tools = "code_actions_apply code_actions_list code_actions_preview code_actions_revert code_document_symbols "
            + "document_close document_open document_read document_save document_write")]
    public Task MultiDocumentPreviewConflictApplyAndOwnedRecovery() => Contract(async test =>
    {
        const string TargetText =
            "internal static class MultiFileTarget { internal static int Calculate(int value) => value + 123; }\r\n";

        const string CallerText =
            "internal static class MultiFileCaller { internal static int Call() => MultiFileTarget.Calculate(7); }\r\n";

        var (target, caller) = (test.PathOf("MultiFileTarget.cs"), test.PathOf("MultiFileCaller.cs"));
        await File.WriteAllTextAsync(target, TargetText);
        await File.WriteAllTextAsync(caller, CallerText);
        await test.Ok(new DocumentOpen(target));
        await test.Ok(new DocumentOpen(caller));

        // The tool reports no outline until the compiler workspace has the new file.
        var symbols = await test.WaitFor(
            "caller workspace inclusion",
            async () =>
                (await test.Ok(new CodeDocumentSymbols(caller))).Items() is { Count: >= 2 } rows
                    ? rows.Cast<string>().ToArray()
                    : null);

        test.Check(
            symbols.Count(symbol => Regex.IsMatch(symbol, @"^MultiFileCaller \(NamedType\) .+:1:1$")) == 1
                && symbols.Count(symbol => symbol.StartsWith("MultiFileCaller.Call (Method) ")) == 1,
            $"Document symbols did not list the caller type and method: {string.Join(" | ", symbols)}");

        var place = new Place(target, TargetText.IndexOf("123") + 1);

        var first = await test.WaitFor(
            "multi-document refactoring preview",
            () => FindPreview(test, place, changes: 2),
            seconds: 30);

        var developerText = CallerText + "// developer conflict";
        await test.Write(caller, developerText);
        var rejected = await test.Try(place.Apply(first));

        test.Check(
            !rejected.Succeeded && rejected.ErrorCode == "stale_action",
            "Edit in another affected document did not invalidate the preview.");

        test.Check(
            await test.Text(target) == TargetText && await test.Text(caller) == developerText,
            "Rejected multi-file action overwrote source.");

        await test.Write(caller, CallerText);
        var fresh = await FindPreview(test, place, changes: 2);
        test.Check(fresh is not null, "No fresh multi-document action was found.");
        var applied = await test.Ok(place.Apply(fresh!));

        test.Check(
            applied.GetString("outcome") == "applied"
                && applied.Items("files").Count >= 2
                && applied.GetString("recoveryId") is { Length: > 0 },
            "Multi-document application was not verified.");

        var restored = await test.Ok(new CodeActionsRevert(applied.RequiredText("recoveryId")));
        test.Check(restored.GetString("outcome") == "reverted", "Owned multi-document recovery failed.");

        test.Check(
            await test.Text(target) == TargetText && await test.Text(caller) == CallerText,
            "Recovery did not restore both original documents.");

        await test.SaveAndClose(target, TargetText);
        await test.SaveAndClose(caller, CallerText);
    });

    [QaCase("S06-C002", "Automation: exact code-action preview rejects a conflicting live edit",
        Priority.P0, Fixture.Contracts,
        Tools = "code_actions_apply code_actions_list code_actions_preview document_write")]
    public Task ExactCodeActionPreviewRejectsAConflictingLiveEdit() => Contract(async test =>
    {
        const string Text = "class Example { void M() { string x = 123; } }";
        await test.Write(Scratch, Text);
        var place = new Place(Scratch, Text.IndexOf("123") + 1);
        var actionId = await FindPreview(test, place, changes: 1);

        test.Check(
            actionId is not null,
            "No source-only code action could be previewed for the controlled compiler error.");

        test.Check(await test.Text() == Text, "Preview changed the live buffer.");
        const string Changed = Text + " // developer edit";
        await test.Write(Scratch, Changed);

        await test.Refused(place.Apply(actionId!), "stale_action", "Stale preview was applied.");

        test.Check(await test.Text() == Changed, "Rejected action overwrote the developer edit.");
    });

    [QaCase("S06-C003", "Automation: code action apply save and guarded recovery preserve encoding",
        Priority.P0, Fixture.Contracts,
        Tools = "code_actions_apply code_actions_list code_actions_preview code_actions_revert document_close "
            + "document_open document_read document_save document_write")]
    public Task CodeActionApplySaveAndGuardedRecoveryPreserveEncoding() => Contract(async test =>
    {
        RequireEnglish(test);
        const string Text = "class EncodedAction { void M() { int value = 123; System.GC.KeepAlive(value); } }\r\n";
        var path = test.PathOf("EncodedAction.cs");
        await File.WriteAllTextAsync(path, Text, Encoding.Unicode);
        await test.Ok(new DocumentOpen(path));
        var place = new Place(path, Text.IndexOf("123") + 1);

        var action = await test.WaitFor(
            "numeric code action discovery",
            async () =>
                Actions(await test.Ok(place.List())).FirstOrDefault(candidate =>
                    candidate.GetString("title") == "Convert number > Convert to hex"));

        var chosen = action.RequiredText("actionId");

        test.Check(
            ChangedDocuments(await test.Ok(place.Preview(chosen))) == 1,
            "Preview version evidence is missing.");

        var applied = await test.Ok(place.Apply(chosen));

        test.Check(
            applied.GetString("outcome") == "applied" && applied.GetString("recoveryId") is { Length: > 0 },
            "Verified apply/recovery receipt is missing.");

        test.Check(
            Regex.IsMatch(await test.Text(path), "0[xX]7[bB]"),
            "Applied content does not match its verified version.");

        await test.Ok(new DocumentSave(path));
        var bytes = SharedFile.ReadAllBytes(path);

        test.Check(
            bytes is [0xFF, 0xFE, ..] && (await SharedFile.ReadAllTextAsync(path)).EndsWith("\r\n"),
            "Code action changed UTF-16 BOM or CRLF encoding.");

        var reverted = await test.Ok(new CodeActionsRevert(applied.RequiredText("recoveryId")));

        test.Check(
            reverted.GetString("outcome") == "reverted" && reverted.GetString("recoveryId") is { Length: > 0 },
            "Guarded recovery did not return verified evidence.");

        test.Check(await test.Text(path) == Text, "Recovery did not restore exact original source.");
        var developerText = Text + "// developer changed this document";
        await test.Write(path, developerText);
        var blocked = await test.Try(new CodeActionsRevert(reverted.RequiredText("recoveryId")));

        test.Check(
            !blocked.Succeeded && blocked.ErrorCode == "stale_action",
            "Recovery overwrote a later developer edit.");

        test.Check(await test.Text(path) == developerText, "Rejected recovery changed the developer buffer.");
        await test.SaveAndClose(path, Text);
    });

    [QaCase("S06-C014", "Code actions: a change to a closed file can be reverted", Priority.P0, Fixture.Contracts,
        Tools = "code_actions_apply code_actions_list code_actions_revert document_list")]
    public Task AChangeToAClosedFileCanBeReverted() => Contract(async test =>
    {
        RequireEnglish(test);
        const string Text = "class ClosedAction { void M() { int value = 123; System.GC.KeepAlive(value); } }\r\n";
        var path = test.PathOf("ClosedAction.cs");
        await File.WriteAllTextAsync(path, Text);
        var place = new Place(path, Text.IndexOf("123") + 1);

        var action = await test.WaitFor(
            "numeric code action in the closed file",
            async () =>
                Actions(await test.Ok(place.List())).FirstOrDefault(candidate =>
                    candidate.GetString("title") == "Convert number > Convert to hex"));

        var applied = await test.Ok(place.Apply(action.RequiredText("actionId")));
        test.Check(applied.GetString("outcome") == "applied", "The action was not applied to the closed file.");

        test.Check(
            Regex.IsMatch(await SharedFile.ReadAllTextAsync(path), "0[xX]7[bB]"),
            "The action did not change the closed file on disk.");

        test.Check(
            !JsonValue.Text(await test.Ok(new DocumentList())).Contains("ClosedAction.cs"),
            "The file is open, so the case would not test a closed one.");

        // Visual Studio notices the changed file and reads it again, as it does before a user's next call.
        await Task.Delay(TimeSpan.FromSeconds(4));
        var reverted = await test.Try(new CodeActionsRevert(applied.RequiredText("recoveryId")));

        test.Check(
            reverted.Succeeded && reverted.Value.GetString("outcome") == "reverted",
            $"The change to the closed file was not reverted: {reverted.Short()}");

        test.Check(
            await SharedFile.ReadAllTextAsync(path) == Text,
            "The closed file does not hold its original text after the revert.");
    });

    private static List<object?> Actions(object? listed) =>
        listed is List<object?> rows ? rows : listed.Items("actions");

    /// <summary>A preview lists its changes by document. A refused one has an empty array instead.</summary>
    internal static int ChangedDocuments(object? preview) =>
        preview.Get("changes") is Dictionary<string, object?> documents
            ? documents.Count
            : preview.Items("changes").Count;

    /// <summary>The first action whose preview changes at least this many documents.</summary>
    private static async Task<string?> FindPreview(ContractSteps test, Place place, int changes)
    {
        foreach (var action in Actions(await test.Ok(place.List())))
        {
            var actionId = action.RequiredText("actionId");
            var preview = await test.Try(place.Preview(actionId));

            if (preview.Succeeded && ChangedDocuments(preview.Value) >= changes)
            {
                return actionId;
            }
        }

        return null;
    }

    /// <summary>A place in the first line of a document, and what can be done with the code there.</summary>
    private sealed record Place(string Path, int Column)
    {
        public CodeActionsList List() => new(Path, 1, Column);
        public CodeActionsPreview Preview(string actionId) => new(Path, 1, Column, actionId);
        public CodeActionsApply Apply(string actionId) => new(Path, 1, Column, actionId: actionId);
    }
}
