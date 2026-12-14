using System.Threading;
using System.Threading.Tasks;
using DocumentCleanupRequest = NetVsMcp.Vsix.Capabilities.Editing.DocumentCleanupRequest;
using DocumentCleanupResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentCleanupResult;
using DocumentCloseRequest = NetVsMcp.Vsix.Capabilities.Editing.DocumentCloseRequest;
using DocumentCloseResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentCloseResult;
using DocumentListResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentListResult;
using DocumentMutationResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentMutationResult;
using DocumentReadResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentReadResult;
using DocumentSaveRequest = NetVsMcp.Vsix.Capabilities.Editing.DocumentSaveRequest;
using DocumentWriteRequest = NetVsMcp.Vsix.Capabilities.Editing.DocumentWriteRequest;
using EditDecisionRequest = NetVsMcp.Vsix.Capabilities.Editing.EditDecisionRequest;
using EditDecisionResult = NetVsMcp.Vsix.Capabilities.Editing.EditDecisionResult;
using EditorDocumentInfo = NetVsMcp.Vsix.Capabilities.Editing.EditorDocumentInfo;
using EditorFindRequest = NetVsMcp.Vsix.Capabilities.Editing.EditorFindRequest;
using EditorGotoLineRequest = NetVsMcp.Vsix.Capabilities.Editing.EditorGotoLineRequest;
using EditorInsertRequest = NetVsMcp.Vsix.Capabilities.Editing.EditorInsertRequest;
using EditorReplaceRequest = NetVsMcp.Vsix.Capabilities.Editing.EditorReplaceRequest;
using EditPreviewRequest = NetVsMcp.Vsix.Capabilities.Editing.EditPreviewRequest;
using EditPreviewResult = NetVsMcp.Vsix.Capabilities.Editing.EditPreviewResult;
using FindInFilesRequest = NetVsMcp.Vsix.Capabilities.Editing.FindInFilesRequest;
using PendingEditListResult = NetVsMcp.Vsix.Capabilities.Editing.PendingEditListResult;
using SelectionInfo = NetVsMcp.Vsix.Capabilities.Editing.SelectionInfo;
using SelectionSetRequest = NetVsMcp.Vsix.Capabilities.Editing.SelectionSetRequest;
using TextSearchResult = NetVsMcp.Vsix.Capabilities.Editing.TextSearchResult;

namespace NetVsMcp.Vsix.Capabilities.Interfaces;

internal interface IEditorCapabilityService
{
    Task<EditorDocumentInfo?> GetActiveDocumentAsync(CancellationToken cancellationToken);
    Task<DocumentListResult> ListDocumentsAsync(CancellationToken cancellationToken);
    Task<DocumentCloseResult> CloseDocumentAsync(DocumentCloseRequest request, CancellationToken cancellationToken);
    Task<DocumentReadResult> ReadDocumentAsync(string path, CancellationToken cancellationToken);
    Task<TextSearchResult> FindInDocumentAsync(EditorFindRequest request, CancellationToken cancellationToken);
    Task<TextSearchResult> FindInFilesAsync(FindInFilesRequest request, CancellationToken cancellationToken);
    Task<EditorDocumentInfo> OpenDocumentAsync(string path, CancellationToken cancellationToken);
    Task<SelectionInfo?> GetSelectionAsync(CancellationToken cancellationToken);
    Task<DocumentMutationResult> WriteDocumentAsync(DocumentWriteRequest request, CancellationToken cancellationToken);
    Task<DocumentMutationResult> SaveDocumentAsync(DocumentSaveRequest request, CancellationToken cancellationToken);
    Task<DocumentMutationResult> InsertAsync(EditorInsertRequest request, CancellationToken cancellationToken);
    Task<DocumentMutationResult> ReplaceAsync(EditorReplaceRequest request, CancellationToken cancellationToken);
    Task<EditorDocumentInfo> GoToLineAsync(EditorGotoLineRequest request, CancellationToken cancellationToken);
    Task<SelectionInfo> SetSelectionAsync(SelectionSetRequest request, CancellationToken cancellationToken);
    Task<DocumentCleanupResult> CleanupDocumentAsync(DocumentCleanupRequest request, CancellationToken cancellationToken);
    Task<EditPreviewResult> PreviewEditAsync(EditPreviewRequest request, CancellationToken cancellationToken);
    Task<EditDecisionResult> ApproveEditAsync(EditDecisionRequest request, CancellationToken cancellationToken);
    Task<EditDecisionResult> RejectEditAsync(EditDecisionRequest request, CancellationToken cancellationToken);
    Task<PendingEditListResult> ListPendingEditsAsync(CancellationToken cancellationToken);
}
