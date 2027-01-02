using System;
using System.Collections.Generic;
using System.Linq;

namespace NetVsMcp.Vsix.Capabilities.Editing;

internal sealed class EditDocumentSnapshot(
    bool exists, string text, string? fileHash = null, bool hasUnsavedChanges = false, bool? matchesFile = null)
{
    public bool Exists { get; } = exists;
    public string Text { get; } = text;

    /// <summary>The file under the document. The text of an open document does not show that another program changed it.</summary>
    public string? FileHash { get; } = fileHash;
    public bool HasUnsavedChanges { get; } = hasUnsavedChanges;

    /// <summary>Whether a document without unsaved changes shows its file; null when unknown.</summary>
    public bool? MatchesFile { get; } = matchesFile;

    /// <summary>Whether an edit previewed on this snapshot can be applied to the current one.</summary>
    public bool Matches(EditDocumentSnapshot current) =>
        Exists == current.Exists && string.Equals(Text, current.Text, StringComparison.Ordinal) && IsFileCurrent(current);

    private bool IsFileCurrent(EditDocumentSnapshot current)
    {
        // Saving the document itself also changes the file, so its text decides when there is nothing unsaved.
        if (!current.HasUnsavedChanges && current.MatchesFile is { } matches)
            return matches;
        return FileHash is null || current.FileHash is null || FileHash == current.FileHash;
    }
}

internal sealed class PendingEdit(
    PendingEditInfo info, EditPreviewRequest request, EditDocumentSnapshot snapshot)
{
    public PendingEditInfo Info { get; } = info;
    public EditPreviewRequest Request { get; } = request;
    public EditDocumentSnapshot Snapshot { get; } = snapshot;
}

/// <summary>Keeps unsuccessful decisions retryable and prevents concurrent application of a preview.</summary>
internal sealed class PendingEditStore
{
    private readonly object gate = new();
    private readonly Dictionary<string, PendingEdit> edits = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> applying = new(StringComparer.OrdinalIgnoreCase);

    public void Add(PendingEdit edit)
    {
        lock (gate)
            edits.Add(edit.Info.EditId, edit);
    }

    public PendingEditInfo[] List()
    {
        lock (gate)
            return edits.Values.OrderBy(edit => edit.Info.CreatedUtc).Select(edit => edit.Info).ToArray();
    }

    public EditDecisionResult Reject(string editId)
    {
        lock (gate)
        {
            if (applying.Contains(editId))
                return Failure(editId, "Pending edit is currently being applied.");
            if (!edits.TryGetValue(editId, out var edit))
                return Failure(editId, "Pending edit was not found.");
            edits.Remove(editId);
            return new EditDecisionResult(true, "Pending edit rejected.", editId, false, edit.Info, null);
        }
    }

    // The caller runs both callbacks synchronously on the VS UI thread: no await between
    // reading the live buffer and applying the checked edit at its captured coordinates.
    public EditDecisionResult Approve(
        string editId,
        Func<PendingEdit, EditDocumentSnapshot> readCurrent,
        Func<PendingEdit, DocumentMutationResult> apply)
    {
        PendingEdit edit;
        lock (gate)
        {
            if (!edits.TryGetValue(editId, out edit))
                return Failure(editId, "Pending edit was not found.");
            if (!applying.Add(editId))
                return Failure(editId, "Pending edit is currently being applied.");
        }

        try
        {
            if (!edit.Snapshot.Matches(readCurrent(edit)))
                return new EditDecisionResult(false,
                    "Document changed since this edit was previewed. No changes were applied. Reject this pending edit and create a fresh preview.",
                    editId, false, edit.Info, null);

            var mutation = apply(edit);
            if (mutation.Success)
            {
                lock (gate)
                    edits.Remove(editId);
            }

            return new EditDecisionResult(mutation.Success, mutation.Message, editId,
                mutation.Success, edit.Info, mutation);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DocumentNotSavedException ex)
        {
            // The document has the edit, so that approving it again could only fail.
            lock (gate)
                edits.Remove(editId);
            return new EditDecisionResult(false, ex.Message, editId, true, edit.Info, null);
        }
        catch (Exception ex)
        {
            return new EditDecisionResult(false, ex.Message, editId, false, edit.Info, null);
        }
        finally
        {
            lock (gate)
                applying.Remove(editId);
        }
    }

    private static EditDecisionResult Failure(string editId, string message) =>
        new(false, message, editId, false, null, null);
}
