using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Capabilities.Navigation;
using CallHierarchyRequest = NetVsMcp.Vsix.Capabilities.Navigation.CallHierarchyRequest;
using CallHierarchyResult = NetVsMcp.Vsix.Capabilities.Navigation.CallHierarchyResult;
using CodeWorkspaceSymbolsRequest = NetVsMcp.Vsix.Capabilities.Navigation.CodeWorkspaceSymbolsRequest;
using CodeWorkspaceSymbolsResult = NetVsMcp.Vsix.Capabilities.Navigation.CodeWorkspaceSymbolsResult;
using FindImplementationsResult = NetVsMcp.Vsix.Capabilities.Navigation.FindImplementationsResult;
using FindReferencesResult = NetVsMcp.Vsix.Capabilities.Navigation.FindReferencesResult;
using GoToDefinitionResult = NetVsMcp.Vsix.Capabilities.Navigation.GoToDefinitionResult;
using RenameSymbolApplyResult = NetVsMcp.Vsix.Capabilities.Navigation.RenameSymbolApplyResult;
using RenameSymbolPreviewResult = NetVsMcp.Vsix.Capabilities.Navigation.RenameSymbolPreviewResult;
using RenameSymbolRequest = NetVsMcp.Vsix.Capabilities.Navigation.RenameSymbolRequest;

namespace NetVsMcp.Vsix.Capabilities.Interfaces;

internal interface INavigationCapabilityService
{
    Task<GoToDefinitionResult> GoToDefinitionAsync(string documentPath, int line, int column, CancellationToken cancellationToken);
    Task<FindReferencesResult> FindReferencesAsync(string documentPath, int line, int column, CancellationToken cancellationToken);
    Task<FindImplementationsResult> FindImplementationsAsync(string documentPath, int line, int column, CancellationToken cancellationToken);
    Task<CodeWorkspaceSymbolsResult> WorkspaceSymbolsAsync(CodeWorkspaceSymbolsRequest request, CancellationToken cancellationToken);
    Task<CallHierarchyResult> CallHierarchyAsync(CallHierarchyRequest request, CancellationToken cancellationToken);
    Task<RenameSymbolPreviewResult> RenameSymbolPreviewAsync(RenameSymbolRequest request, CancellationToken cancellationToken);
    Task<RenameSymbolApplyResult> RenameSymbolApplyAsync(RenameSymbolRequest request, CancellationToken cancellationToken);
    Task<DocumentSymbolsResult> ListDocumentSymbolsAsync(string? documentPath, CancellationToken cancellationToken);
}
