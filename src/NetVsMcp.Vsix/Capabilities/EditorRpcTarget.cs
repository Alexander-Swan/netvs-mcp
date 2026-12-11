using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Contracts.Editing;

namespace NetVsMcp.Vsix;

internal sealed class EditorRpcTarget
{
    private readonly IEditorCapabilityService editor;

    public EditorRpcTarget(IEditorCapabilityService editor)
    {
        this.editor = editor;
    }

    public Task<EditorDocumentInfo?> DocumentActiveAsync(CancellationToken cancellationToken)
    {
        return editor.GetActiveDocumentAsync(cancellationToken);
    }

    public Task<DocumentListResult> DocumentListAsync(CancellationToken cancellationToken)
    {
        return editor.ListDocumentsAsync(cancellationToken);
    }

    public Task<DocumentCloseResult> DocumentCloseAsync(DocumentCloseRequest request, CancellationToken cancellationToken)
    {
        return editor.CloseDocumentAsync(request, cancellationToken);
    }

    public async Task<NetVsMcp.Contracts.Editing.DocumentReadResult> DocumentReadAsync(NetVsMcp.Contracts.Editing.DocumentReadRequest request, CancellationToken cancellationToken)
    {
        var result = await editor.ReadDocumentAsync(request.Path, cancellationToken).ConfigureAwait(false);
        var document = result.Document;
        var response = new NetVsMcp.Contracts.Editing.DocumentReadResult(
            new NetVsMcp.Contracts.Editing.EditorDocumentInfo(document.Name, document.Path, document.Language, document.IsOpen, document.IsSaved),
            result.Text, result.Source, result.UsedLiveBuffer);
        if (request.StartLine is not int startLine)
            return response;

        cancellationToken.ThrowIfCancellationRequested();
        return NetVsMcp.Contracts.Editing.DocumentReadRange.Select(response, startLine, request.LineCount, request.StartColumn ?? 1);
    }

    public Task<TextSearchResult> EditorFindAsync(EditorFindRequest request, CancellationToken cancellationToken)
    {
        return editor.FindInDocumentAsync(request, cancellationToken);
    }

    public Task<TextSearchResult> FindInFilesAsync(FindInFilesRequest request, CancellationToken cancellationToken)
    {
        return editor.FindInFilesAsync(request, cancellationToken);
    }

    public Task<EditorDocumentInfo> DocumentOpenAsync(DocumentOpenRequest request, CancellationToken cancellationToken)
    {
        return editor.OpenDocumentAsync(request.Path, cancellationToken);
    }

    public Task<SelectionInfo?> SelectionGetAsync(CancellationToken cancellationToken)
    {
        return editor.GetSelectionAsync(cancellationToken);
    }

    public Task<DocumentMutationResult> DocumentWriteAsync(DocumentWriteRequest request, CancellationToken cancellationToken)
    {
        return editor.WriteDocumentAsync(request, cancellationToken);
    }

    public Task<DocumentMutationResult> DocumentSaveAsync(DocumentSaveRequest request, CancellationToken cancellationToken)
    {
        return editor.SaveDocumentAsync(request, cancellationToken);
    }

    public Task<DocumentMutationResult> EditorInsertAsync(EditorInsertRequest request, CancellationToken cancellationToken)
    {
        return editor.InsertAsync(request, cancellationToken);
    }

    public Task<DocumentMutationResult> EditorReplaceAsync(EditorReplaceRequest request, CancellationToken cancellationToken)
    {
        return editor.ReplaceAsync(request, cancellationToken);
    }

    public Task<EditorDocumentInfo> EditorGotoLineAsync(EditorGotoLineRequest request, CancellationToken cancellationToken)
    {
        return editor.GoToLineAsync(request, cancellationToken);
    }

    public Task<SelectionInfo> SelectionSetAsync(SelectionSetRequest request, CancellationToken cancellationToken)
    {
        return editor.SetSelectionAsync(request, cancellationToken);
    }

    public Task<DocumentCleanupResult> DocumentCleanupAsync(DocumentCleanupRequest request, CancellationToken cancellationToken)
    {
        return editor.CleanupDocumentAsync(request, cancellationToken);
    }

    public Task<EditPreviewResult> EditPreviewAsync(EditPreviewRequest request, CancellationToken cancellationToken)
    {
        return editor.PreviewEditAsync(request, cancellationToken);
    }

    public Task<EditDecisionResult> EditApproveAsync(EditDecisionRequest request, CancellationToken cancellationToken)
    {
        return editor.ApproveEditAsync(request, cancellationToken);
    }

    public Task<EditDecisionResult> EditRejectAsync(EditDecisionRequest request, CancellationToken cancellationToken)
    {
        return editor.RejectEditAsync(request, cancellationToken);
    }

    public Task<PendingEditListResult> EditListPendingAsync(CancellationToken cancellationToken)
    {
        return editor.ListPendingEditsAsync(cancellationToken);
    }
}

internal sealed class DocumentOpenRequest
{
    public string Path { get; set; } = string.Empty;
}
