using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Vsix.Capabilities.Build;
using NetVsMcp.Vsix.Capabilities.Debugging.Rpc;
using NetVsMcp.Vsix.Capabilities.Debugging.Services;
using NetVsMcp.Vsix.Capabilities.Editing;
using NetVsMcp.Vsix.Capabilities.GeneralIde;
using NetVsMcp.Vsix.Capabilities.Navigation;
using NetVsMcp.Vsix.Capabilities.Projects;
using NetVsMcp.Vsix.Sessions;
using StreamJsonRpc;
using AutomationRequest = NetVsMcp.Vsix.Capabilities.Automation.AutomationRequest;
using AutomationResult = NetVsMcp.Vsix.Capabilities.Automation.AutomationResult;
using BreakpointEnableRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.BreakpointEnableRequest;
using BreakpointEnableResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.BreakpointEnableResult;
using BreakpointInfo = NetVsMcp.Vsix.Capabilities.Debugging.Models.BreakpointInfo;
using BreakpointListResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.BreakpointListResult;
using BreakpointRemoveRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.BreakpointRemoveRequest;
using BreakpointRemoveResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.BreakpointRemoveResult;
using BreakpointSetRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.BreakpointSetRequest;
using BuildConfigurationInfo = NetVsMcp.Vsix.Capabilities.Build.BuildConfigurationInfo;
using BuildConfigurationSetRequest = NetVsMcp.Vsix.Capabilities.Build.BuildConfigurationSetRequest;
using BuildProjectRequest = NetVsMcp.Vsix.Capabilities.Build.BuildProjectRequest;
using BuildSolutionRequest = NetVsMcp.Vsix.Capabilities.Build.BuildSolutionRequest;
using BuildSolutionResult = NetVsMcp.Vsix.Capabilities.Build.BuildSolutionResult;
using BuildStatusInfo = NetVsMcp.Vsix.Capabilities.Build.BuildStatusInfo;
using CallHierarchyRequest = NetVsMcp.Vsix.Capabilities.Navigation.CallHierarchyRequest;
using CallHierarchyResult = NetVsMcp.Vsix.Capabilities.Navigation.CallHierarchyResult;
using CallStackRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.CallStackRequest;
using CallStackResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.CallStackResult;
using CodeActionsApplyRequest = NetVsMcp.Vsix.Capabilities.Editing.CodeActionsApplyRequest;
using CodeActionsApplyResult = NetVsMcp.Vsix.Capabilities.Editing.CodeActionsApplyResult;
using CodeActionsListRequest = NetVsMcp.Vsix.Capabilities.Editing.CodeActionsListRequest;
using CodeActionsListResult = NetVsMcp.Vsix.Capabilities.Editing.CodeActionsListResult;
using CodePositionRequest = NetVsMcp.Vsix.Capabilities.Navigation.CodePositionRequest;
using CodeWorkspaceSymbolsRequest = NetVsMcp.Vsix.Capabilities.Navigation.CodeWorkspaceSymbolsRequest;
using CodeWorkspaceSymbolsResult = NetVsMcp.Vsix.Capabilities.Navigation.CodeWorkspaceSymbolsResult;
using DebugAttachRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugAttachRequest;
using DebugAttachResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugAttachResult;
using DebugFrameInspectionResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugFrameInspectionResult;
using DebuggedProcessListResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebuggedProcessListResult;
using DebuggerStateInfo = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebuggerStateInfo;
using DebugSelectFrameRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugSelectFrameRequest;
using DebugSelectFrameResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugSelectFrameResult;
using DebugSetVariableRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugSetVariableRequest;
using DebugSetVariableResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugSetVariableResult;
using DebugStepRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugStepRequest;
using DebugThreadListResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.DebugThreadListResult;
using DocumentCleanupRequest = NetVsMcp.Vsix.Capabilities.Editing.DocumentCleanupRequest;
using DocumentCleanupResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentCleanupResult;
using DocumentCloseRequest = NetVsMcp.Vsix.Capabilities.Editing.DocumentCloseRequest;
using DocumentCloseResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentCloseResult;
using DocumentListResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentListResult;
using DocumentMutationResult = NetVsMcp.Vsix.Capabilities.Editing.DocumentMutationResult;
using DocumentOpenRequest = NetVsMcp.Vsix.Capabilities.Editing.DocumentOpenRequest;
using DocumentSaveRequest = NetVsMcp.Vsix.Capabilities.Editing.DocumentSaveRequest;
using DocumentSymbolInfo = NetVsMcp.Vsix.Capabilities.Navigation.DocumentSymbolInfo;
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
using ErrorListRequest = NetVsMcp.Vsix.Capabilities.Build.ErrorListRequest;
using ErrorListResult = NetVsMcp.Vsix.Capabilities.Build.ErrorListResult;
using EvaluateExpressionRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.EvaluateExpressionRequest;
using EvaluateExpressionResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.EvaluateExpressionResult;
using ExceptionSettingsRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.ExceptionSettingsRequest;
using ExceptionSettingsResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ExceptionSettingsResult;
using ExecuteCommandRequest = NetVsMcp.Vsix.Capabilities.GeneralIde.ExecuteCommandRequest;
using ExecuteCommandResult = NetVsMcp.Vsix.Capabilities.GeneralIde.ExecuteCommandResult;
using FindImplementationsResult = NetVsMcp.Vsix.Capabilities.Navigation.FindImplementationsResult;
using FindInFilesRequest = NetVsMcp.Vsix.Capabilities.Editing.FindInFilesRequest;
using FindReferencesResult = NetVsMcp.Vsix.Capabilities.Navigation.FindReferencesResult;
using GoToDefinitionResult = NetVsMcp.Vsix.Capabilities.Navigation.GoToDefinitionResult;
using HotReloadApplyResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.HotReloadApplyResult;
using ImmediateExecuteRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.ImmediateExecuteRequest;
using ImmediateExecuteResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ImmediateExecuteResult;
using LocalProcessListResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.LocalProcessListResult;
using LocalsResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.LocalsResult;
using NugetListRequest = NetVsMcp.Vsix.Capabilities.Projects.NugetListRequest;
using NugetListResult = NetVsMcp.Vsix.Capabilities.Projects.NugetListResult;
using NugetMutationResult = NetVsMcp.Vsix.Capabilities.Projects.NugetMutationResult;
using NugetPackageMutationRequest = NetVsMcp.Vsix.Capabilities.Projects.NugetPackageMutationRequest;
using NugetSearchRequest = NetVsMcp.Vsix.Capabilities.Projects.NugetSearchRequest;
using NugetSearchResult = NetVsMcp.Vsix.Capabilities.Projects.NugetSearchResult;
using OutputPaneListResult = NetVsMcp.Vsix.Capabilities.Build.OutputPaneListResult;
using OutputPaneRequest = NetVsMcp.Vsix.Capabilities.Build.OutputPaneRequest;
using OutputReadRequest = NetVsMcp.Vsix.Capabilities.Build.OutputReadRequest;
using OutputReadResult = NetVsMcp.Vsix.Capabilities.Build.OutputReadResult;
using OutputWriteRequest = NetVsMcp.Vsix.Capabilities.Build.OutputWriteRequest;
using PackageRestoreRequest = NetVsMcp.Vsix.Capabilities.Projects.PackageRestoreRequest;
using PackageRestoreResult = NetVsMcp.Vsix.Capabilities.Projects.PackageRestoreResult;
using ParallelStacksResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ParallelStacksResult;
using ParallelWatchResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ParallelWatchResult;
using PendingEditListResult = NetVsMcp.Vsix.Capabilities.Editing.PendingEditListResult;
using ProcessDetachRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.ProcessDetachRequest;
using ProcessDetachResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ProcessDetachResult;
using ProcessTerminateRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.ProcessTerminateRequest;
using ProcessTerminateResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ProcessTerminateResult;
using ProjectFileRequest = NetVsMcp.Vsix.Capabilities.Projects.ProjectFileRequest;
using ProjectFileResult = NetVsMcp.Vsix.Capabilities.Projects.ProjectFileResult;
using ProjectInfo = NetVsMcp.Vsix.Capabilities.Projects.ProjectInfo;
using ProjectInfoRequest = NetVsMcp.Vsix.Capabilities.Projects.ProjectInfoRequest;
using ProjectListResult = NetVsMcp.Vsix.Capabilities.Projects.ProjectListResult;
using ProjectReferenceRequest = NetVsMcp.Vsix.Capabilities.Projects.ProjectReferenceRequest;
using ProjectReferenceResult = NetVsMcp.Vsix.Capabilities.Projects.ProjectReferenceResult;
using RenameSymbolApplyResult = NetVsMcp.Vsix.Capabilities.Navigation.RenameSymbolApplyResult;
using RenameSymbolPreviewResult = NetVsMcp.Vsix.Capabilities.Navigation.RenameSymbolPreviewResult;
using RenameSymbolRequest = NetVsMcp.Vsix.Capabilities.Navigation.RenameSymbolRequest;
using SelectionInfo = NetVsMcp.Vsix.Capabilities.Editing.SelectionInfo;
using SelectionSetRequest = NetVsMcp.Vsix.Capabilities.Editing.SelectionSetRequest;
using SolutionAddProjectRequest = NetVsMcp.Vsix.Capabilities.Projects.SolutionAddProjectRequest;
using SolutionInfoResult = NetVsMcp.Vsix.Capabilities.Projects.SolutionInfoResult;
using SolutionOpenRequest = NetVsMcp.Vsix.Capabilities.Projects.SolutionOpenRequest;
using StartupProjectResult = NetVsMcp.Vsix.Capabilities.Projects.StartupProjectResult;
using StartupProjectSetRequest = NetVsMcp.Vsix.Capabilities.Projects.StartupProjectSetRequest;
using TaskListAddRequest = NetVsMcp.Vsix.Capabilities.Build.TaskListAddRequest;
using TaskListMutationRequest = NetVsMcp.Vsix.Capabilities.Build.TaskListMutationRequest;
using TaskListMutationResult = NetVsMcp.Vsix.Capabilities.Build.TaskListMutationResult;
using TaskListRequest = NetVsMcp.Vsix.Capabilities.Build.TaskListRequest;
using TaskListResult = NetVsMcp.Vsix.Capabilities.Build.TaskListResult;
using TaskListSetCheckedRequest = NetVsMcp.Vsix.Capabilities.Build.TaskListSetCheckedRequest;
using TestDebugRequest = NetVsMcp.Vsix.Capabilities.Projects.TestDebugRequest;
using TestDebugResult = NetVsMcp.Vsix.Capabilities.Projects.TestDebugResult;
using TestDiscoverRequest = NetVsMcp.Vsix.Capabilities.Projects.TestDiscoverRequest;
using TestOperationResult = NetVsMcp.Vsix.Capabilities.Projects.TestOperationResult;
using TestResultsRequest = NetVsMcp.Vsix.Capabilities.Projects.TestResultsRequest;
using TestRunRequest = NetVsMcp.Vsix.Capabilities.Projects.TestRunRequest;
using TextSearchResult = NetVsMcp.Vsix.Capabilities.Editing.TextSearchResult;
using ThreadCallStackRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.ThreadCallStackRequest;
using ThreadCallStackResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ThreadCallStackResult;
using ThreadSetFrozenRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.ThreadSetFrozenRequest;
using ThreadSetFrozenResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ThreadSetFrozenResult;
using ThreadSwitchRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.ThreadSwitchRequest;
using ThreadSwitchResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.ThreadSwitchResult;
using ToolWindowRequest = NetVsMcp.Vsix.Capabilities.GeneralIde.ToolWindowRequest;
using ToolWindowResult = NetVsMcp.Vsix.Capabilities.GeneralIde.ToolWindowResult;
using WatchAddRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.WatchAddRequest;
using WatchListRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.WatchListRequest;
using WatchListResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.WatchListResult;
using WatchOperationResult = NetVsMcp.Vsix.Capabilities.Debugging.Models.WatchOperationResult;
using WatchRemoveRequest = NetVsMcp.Vsix.Capabilities.Debugging.Models.WatchRemoveRequest;
using WindowActivateRequest = NetVsMcp.Vsix.Capabilities.GeneralIde.WindowActivateRequest;
using WindowActivateResult = NetVsMcp.Vsix.Capabilities.GeneralIde.WindowActivateResult;
using WindowListResult = NetVsMcp.Vsix.Capabilities.GeneralIde.WindowListResult;

namespace NetVsMcp.Vsix.Capabilities.Shared;

// JSON-RPC error codes in the -32000..-32099 range are reserved for implementation-defined
// server errors per the JSON-RPC 2.0 spec; StreamJsonRpc's own reserved codes stay outside it.
internal static class VsCapabilityRpcErrorCodes
{
    public const int UnhandledCapabilityException = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.UnhandledCapability;
}

internal sealed class VisualStudioCapabilityRpcTarget
{
    private readonly NetVsMcp.Broker.Services.SessionMutationCoordinator mutations = new();
    public Task<NetVsMcp.Contracts.Sessions.SessionAutomationControl> SessionAutomationControlAsync(bool? paused, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        var state = mutations.Inspect("local", paused);
        return Task.FromResult(new NetVsMcp.Contracts.Sessions.SessionAutomationControl(SessionIdentity.CurrentProcessSessionId(), state.Paused, state.Active));
    }
    public Task<NetVsMcp.Contracts.Debugging.BreakpointGroupOperationResult> BreakpointGroupMutateAsync(NetVsMcp.Contracts.Debugging.BreakpointGroupMutationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.BreakpointGroupMutateAsync(request, cancellationToken), nameof(BreakpointGroupMutateAsync));
    private SolutionCapabilityService ExplorerSolution => capabilities.Solution as SolutionCapabilityService
        ?? throw new NotSupportedException("The solution service does not provide Test Explorer.");
    public Task<TestOperationResult> TestExplorerDiscoverAsync(NetVsMcp.Contracts.Testing.TestExplorerRequest request, CancellationToken ct) =>
        InvokeAsync(() => ExplorerSolution.DiscoverExplorerAsync(request, ct), nameof(TestExplorerDiscoverAsync));
    public Task<TestOperationResult> TestExplorerRunAsync(NetVsMcp.Contracts.Testing.TestExplorerRequest request, CancellationToken ct) =>
        InvokeAsync(() => ExplorerSolution.RunExplorerAsync(request, ct), nameof(TestExplorerRunAsync));
    public Task<bool> TestExplorerCancelAsync(NetVsMcp.Contracts.Testing.TestExplorerRequest request, CancellationToken ct) =>
        InvokeAsync(() => ExplorerSolution.CancelExplorerAsync(request, ct), nameof(TestExplorerCancelAsync));
    public Task<NetVsMcp.Contracts.Projects.TestDebugResult> TestExplorerDebugAsync(NetVsMcp.Contracts.Testing.TestExplorerRequest request, CancellationToken ct) =>
        InvokeAsync(() => ExplorerSolution.DebugExplorerAsync(request, ct), nameof(TestExplorerDebugAsync));
    private readonly EditorRpcTarget editor;
    private readonly GeneralIdeRpcTarget generalIde;
    private readonly NavigationRpcTarget navigation;
    private readonly CodeActionsRpcTarget codeActions;
    private readonly BuildRpcTarget build;
    private readonly DebuggerRpcTarget debugger;
    private readonly IAutomationCapabilityService automation;
    private readonly SolutionRpcTarget solution;
    private readonly IVisualStudioSessionSnapshotProvider snapshotProvider;
    private readonly IVisualStudioCapabilityCatalog capabilities;

    public VisualStudioCapabilityRpcTarget(
        IVisualStudioCapabilityCatalog capabilities,
        IVisualStudioSessionSnapshotProvider snapshotProvider)
    {
        this.capabilities = capabilities;
        this.snapshotProvider = snapshotProvider;
        generalIde = new GeneralIdeRpcTarget(capabilities.GeneralIde);
        editor = new EditorRpcTarget(capabilities.Editor);
        navigation = new NavigationRpcTarget(capabilities.Navigation);
        codeActions = new CodeActionsRpcTarget(capabilities.CodeActions);
        build = new BuildRpcTarget(capabilities.Build);
        debugger = new DebuggerRpcTarget(capabilities.Debugger);
        automation = capabilities.Automation;
        solution = new SolutionRpcTarget(capabilities.Solution);
    }

    public async Task<NetVsMcp.Contracts.Protocol.ToolResponse<NetVsMcp.Contracts.Sessions.VsSessionInfo>> GetStatusAsync(CancellationToken cancellationToken)
    {
        try
        {
            var snapshot = await snapshotProvider.CaptureAsync(cancellationToken);
            return NetVsMcp.Contracts.Protocol.ToolResponse<NetVsMcp.Contracts.Sessions.VsSessionInfo>.Ok(VsContractMapping.ToSessionInfo(snapshot, capabilities));
        }
        catch (Exception ex)
        {
            return NetVsMcp.Contracts.Protocol.ToolResponse<NetVsMcp.Contracts.Sessions.VsSessionInfo>.Fail(ex.Message);
        }
    }

    public async Task<NetVsMcp.Contracts.Sessions.SessionCapabilityReport> SessionCapabilitiesAsync(CancellationToken cancellationToken)
    {
        var snapshot = await snapshotProvider.CaptureAsync(cancellationToken);
        await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var componentModel = Microsoft.VisualStudio.Shell.Package.GetGlobalService(typeof(Microsoft.VisualStudio.ComponentModelHost.SComponentModel))
            as Microsoft.VisualStudio.ComponentModelHost.IComponentModel;
        var workspace = componentModel?.GetService<Microsoft.VisualStudio.LanguageServices.VisualStudioWorkspace>();
        var languages = workspace?.CurrentSolution.Projects.Select(p => p.Language).Distinct().OrderBy(p => p).ToArray() ?? Array.Empty<string>();
        var dte = Microsoft.VisualStudio.Shell.Package.GetGlobalService(typeof(EnvDTE.DTE)) as EnvDTE.DTE;
        var paused = dte?.Debugger?.CurrentMode == EnvDTE.dbgDebugMode.dbgBreakMode;
        var features = new List<NetVsMcp.Contracts.Sessions.SessionFeature>
        {
            new("sessionEvents", "supported", "Ordered events with bounded replay and explicit reconciliation gaps."),
            new("guardedInspection", "supported", "Atomic stop/generation validation is available through the stopped-frame RPC."),
            new("breakpointGroupMutation", "supported", "Group enable/remove validates membership and mutates exact handles inside the IDE; colocated caller breakpoints are preserved. Older extensions must not use a name/location fallback."),
            new("inspectionContext", "supported", "Stack, locals, evaluation, watches, and bounded expansion expose pause/process/thread/frame identity and available source positions. Default expression/watch batches pin one frame; optional stack/watch stop guards use the stopped-frame RPC."),
            new("boundedExpansion", "supported", "debug_expand supports pause identity, member paging, cooperative budgets, and explicit function-evaluation opt-in."),
            new("pauseExceptionEvidence", "supported", "debug_exception reads bounded debugger event type/message/code/handling evidence against an exact pause, with optional throwing-thread source location. Missing engine notifications and unsupported fields remain explicit unknowns."),
            new("ownedRunToLocation", paused ? "requiresSingleProcessAndFilterSupport" : "requiresPause", "debug_run_to uses exact pause/process guards and request-owned temporary breakpoint cleanup. Engine relocation and incomplete cleanup are explicit; source checksum matching is not verified."),
            new("sourceChecksumEvidence", paused ? "availableWhenEngineSupports" : "requiresPause", "debug_source_evidence compares engine-supplied SHA-256 document checksums with bounded disk bytes and immutable Roslyn text. Legacy/missing checksums, ambiguous workspace documents, and stale snapshots remain explicit."),
            new("breakpointBindingEvidence", "availableWhenEngineSupports", "breakpoint_diagnostics pages DTE binding/child locations and separately exposes bounded historical engine warning/error notifications. Notifications are not attributed to individual current roots."),
            new("guardedCodeActions", "supported", "Opaque action IDs and exact source-text previews reject stale workspace snapshots; custom and structural operations are unsupported."),
            new("versionedCompilerDiagnostics", "supported", "document_diagnostics pages compiler diagnostics for exact unsaved Roslyn text; build and analyzer diagnostics are separate."),
            new("targetedEvaluation", dte?.Debugger is EnvDTE100.Debugger5 ? "supported" : "unsupported",
                "Frame-specific evaluation requires Debugger5; inspect the selected frame when unavailable."),
            new("semanticNavigation", workspace is null ? "unavailable" : "supported",
                "Roslyn workspace navigation supports documents present in its C#/VB workspace; other language services are not claimed.", "Use find_in_files for text search when no semantic document exists."),
            new("moduleInspection", paused ? "availableWhenEngineSupports" : "requiresPause",
                "Concord modules are probed by module_list; support cannot be inferred from the VS edition.", "Pause the target and call module_list."),
            new("testExplorer", (capabilities.Solution as SolutionCapabilityService)?.ExplorerStatus ?? "unsupported",
                "Optional version-probed IDE backend; build the test project and initialize Test Explorer. CLI remains the default.", "Use backend=test-explorer; selectors are exact native IDs or fully qualified names."),
            new("retainedTestResults", "supported", "CLI/TRX runs retain bounded, immutable result pages for 15 minutes (up to eight runs), including failure stacks and target-scoped parameterized-case fingerprints. Fingerprints are not execution selectors.", "Use test_results_page with the exact runId and follow nextOffset; missing history must not trigger automatic reruns."),
            new("coverage", "requiresCollector", "Run-bound line coverage uses the selected VSTest project's installed coverlet.collector. Collection availability is verified from actual Cobertura output; Test Explorer and branch coverage are not implemented.", "Use test_coverage_run with an explicit projectName, then page results with the returned runId."),
            new("nativeDataBreakpoints", "unsupported", "Data breakpoint automation is not implemented."),
            new("desktopAutomation", "requiresTarget", "UI Automation requires a compatible Windows debuggee; tools are on /mcp-wu."),
            new("browserAutomation", "requiresBackend", "Browser capabilities depend on the connected CDP/RDP backend; tools are on /mcp-wu.")
        };
        return new(VsContractMapping.ToSessionInfo(snapshot, capabilities), NetVsMcp.Contracts.Protocol.VsRpcProtocol.CurrentVersion, languages, features);
    }

    public async Task<NetVsMcp.Contracts.Sessions.VsSessionEventSnapshot> SessionSnapshotAsync(CancellationToken cancellationToken)
    {
        await Microsoft.VisualStudio.Shell.ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        if (capabilities.Debugger is not DebuggerCapabilityService source)
            throw new NotSupportedException("The selected debugger service does not expose event snapshots.");
        return source.CaptureEventSnapshot();
    }

    public Task<NetVsMcp.Contracts.Editing.DocumentDiagnosticsResult> DocumentDiagnosticsAsync(NetVsMcp.Contracts.Editing.DocumentDiagnosticsRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => DocumentDiagnosticReader.ReadAsync(request, cancellationToken), nameof(DocumentDiagnosticsAsync));

    public async Task<NetVsMcp.Contracts.Protocol.ToolResponse<string?>> GetActiveDocumentAsync(CancellationToken cancellationToken)
    {
        try
        {
            var document = await editor.DocumentActiveAsync(cancellationToken);
            return NetVsMcp.Contracts.Protocol.ToolResponse<string?>.Ok(document?.Path ?? document?.Name);
        }
        catch (Exception ex)
        {
            return NetVsMcp.Contracts.Protocol.ToolResponse<string?>.Fail(ex.Message);
        }
    }

    public async Task<NetVsMcp.Contracts.Protocol.ToolResponse<IReadOnlyCollection<string>>> ListDocumentSymbolsAsync(
        string documentPath,
        CancellationToken cancellationToken)
    {
        try
        {
            var request = new DocumentSymbolsRequest
            {
                DocumentPath = string.IsNullOrWhiteSpace(documentPath) ? null : documentPath
            };
            var result = await navigation.CodeDocumentSymbolsAsync(request, cancellationToken);
            var symbols = result.Symbols.Select(FormatSymbolLabel).ToArray();
            return NetVsMcp.Contracts.Protocol.ToolResponse<IReadOnlyCollection<string>>.Ok(symbols);
        }
        catch (Exception ex)
        {
            return NetVsMcp.Contracts.Protocol.ToolResponse<IReadOnlyCollection<string>>.Fail(ex.Message);
        }
    }

    public Task<EditorDocumentInfo?> DocumentActiveAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.DocumentActiveAsync(cancellationToken), nameof(DocumentActiveAsync));

    public Task<DocumentListResult> DocumentListAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.DocumentListAsync(cancellationToken), nameof(DocumentListAsync));

    public Task<DocumentCloseResult> DocumentCloseAsync(DocumentCloseRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.DocumentCloseAsync(request, cancellationToken), nameof(DocumentCloseAsync));

    public Task<ExecuteCommandResult> ExecuteCommandAsync(ExecuteCommandRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => generalIde.ExecuteCommandAsync(request, cancellationToken), nameof(ExecuteCommandAsync));

    public Task<WindowListResult> WindowListAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => generalIde.WindowListAsync(cancellationToken), nameof(WindowListAsync));

    public Task<WindowActivateResult> WindowActivateAsync(WindowActivateRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => generalIde.WindowActivateAsync(request, cancellationToken), nameof(WindowActivateAsync));

    public Task<ToolWindowResult> ToolWindowShowAsync(ToolWindowRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => generalIde.ToolWindowShowAsync(request, cancellationToken), nameof(ToolWindowShowAsync));

    public Task<ToolWindowResult> ToolWindowHideAsync(ToolWindowRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => generalIde.ToolWindowHideAsync(request, cancellationToken), nameof(ToolWindowHideAsync));

    public Task<NetVsMcp.Contracts.Editing.DocumentReadResult> DocumentReadAsync(NetVsMcp.Contracts.Editing.DocumentReadRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.DocumentReadAsync(request, cancellationToken), nameof(DocumentReadAsync));

    public Task<TextSearchResult> EditorFindAsync(EditorFindRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.EditorFindAsync(request, cancellationToken), nameof(EditorFindAsync));

    public Task<TextSearchResult> FindInFilesAsync(FindInFilesRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.FindInFilesAsync(request, cancellationToken), nameof(FindInFilesAsync));

    public Task<EditorDocumentInfo> DocumentOpenAsync(DocumentOpenRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.DocumentOpenAsync(request, cancellationToken), nameof(DocumentOpenAsync));

    public Task<SelectionInfo?> SelectionGetAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.SelectionGetAsync(cancellationToken), nameof(SelectionGetAsync));

    public Task<DocumentMutationResult> DocumentWriteAsync(DocumentWriteRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.DocumentWriteAsync(request, cancellationToken), nameof(DocumentWriteAsync));

    public Task<DocumentMutationResult> DocumentSaveAsync(DocumentSaveRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.DocumentSaveAsync(request, cancellationToken), nameof(DocumentSaveAsync));

    public Task<DocumentMutationResult> EditorInsertAsync(EditorInsertRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.EditorInsertAsync(request, cancellationToken), nameof(EditorInsertAsync));

    public Task<DocumentMutationResult> EditorReplaceAsync(EditorReplaceRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.EditorReplaceAsync(request, cancellationToken), nameof(EditorReplaceAsync));

    public Task<EditorDocumentInfo> EditorGotoLineAsync(EditorGotoLineRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.EditorGotoLineAsync(request, cancellationToken), nameof(EditorGotoLineAsync));

    public Task<SelectionInfo> SelectionSetAsync(SelectionSetRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.SelectionSetAsync(request, cancellationToken), nameof(SelectionSetAsync));

    public Task<DocumentCleanupResult> DocumentCleanupAsync(DocumentCleanupRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.DocumentCleanupAsync(request, cancellationToken), nameof(DocumentCleanupAsync));

    public Task<EditPreviewResult> EditPreviewAsync(EditPreviewRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.EditPreviewAsync(request, cancellationToken), nameof(EditPreviewAsync));

    public Task<EditDecisionResult> EditApproveAsync(EditDecisionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.EditApproveAsync(request, cancellationToken), nameof(EditApproveAsync));

    public Task<EditDecisionResult> EditRejectAsync(EditDecisionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.EditRejectAsync(request, cancellationToken), nameof(EditRejectAsync));

    public Task<PendingEditListResult> EditListPendingAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => editor.EditListPendingAsync(cancellationToken), nameof(EditListPendingAsync));

    public Task<DocumentSymbolsResult> CodeDocumentSymbolsAsync(DocumentSymbolsRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => navigation.CodeDocumentSymbolsAsync(request, cancellationToken), nameof(CodeDocumentSymbolsAsync));

    public Task<GoToDefinitionResult> CodeGoToDefinitionAsync(CodePositionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => navigation.CodeGoToDefinitionAsync(request, cancellationToken), nameof(CodeGoToDefinitionAsync));

    public Task<FindReferencesResult> CodeFindReferencesAsync(CodePositionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => navigation.CodeFindReferencesAsync(request, cancellationToken), nameof(CodeFindReferencesAsync));

    public Task<FindImplementationsResult> CodeFindImplementationsAsync(CodePositionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => navigation.CodeFindImplementationsAsync(request, cancellationToken), nameof(CodeFindImplementationsAsync));

    public Task<CodeWorkspaceSymbolsResult> CodeWorkspaceSymbolsAsync(CodeWorkspaceSymbolsRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => navigation.CodeWorkspaceSymbolsAsync(request, cancellationToken), nameof(CodeWorkspaceSymbolsAsync));

    public Task<RenameSymbolPreviewResult> CodeRenameSymbolPreviewAsync(RenameSymbolRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => navigation.CodeRenameSymbolPreviewAsync(request, cancellationToken), nameof(CodeRenameSymbolPreviewAsync));

    public Task<RenameSymbolApplyResult> CodeRenameSymbolApplyAsync(RenameSymbolRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => navigation.CodeRenameSymbolApplyAsync(request, cancellationToken), nameof(CodeRenameSymbolApplyAsync));

    public Task<CallHierarchyResult> CallHierarchyGetAsync(CallHierarchyRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => navigation.CallHierarchyGetAsync(request, cancellationToken), nameof(CallHierarchyGetAsync));

    public Task<CodeActionsListResult> CodeActionsListAsync(CodeActionsListRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => codeActions.CodeActionsListAsync(request, cancellationToken), nameof(CodeActionsListAsync));

    public Task<CodeActionsApplyResult> CodeActionsApplyVerifiedAsync(CodeActionsApplyRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ActionId)) throw new ArgumentException("actionId is required for guarded application.");
        return InvokeAsync(() => codeActions.CodeActionsApplyAsync(request, cancellationToken), nameof(CodeActionsApplyVerifiedAsync));
    }

    public Task<CodeActionsApplyResult> CodeActionsPreviewAsync(CodeActionsApplyRequest request, CancellationToken cancellationToken)
    {
        request.PreviewOnly = true;
        if (string.IsNullOrWhiteSpace(request.ActionId)) throw new ArgumentException("actionId is required for guarded application.");
        return InvokeAsync(() => codeActions.CodeActionsApplyAsync(request, cancellationToken), nameof(CodeActionsPreviewAsync));
    }

    public Task<CodeActionsApplyResult> CodeActionsRevertAsync(NetVsMcp.Contracts.Navigation.CodeActionRecoveryRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => codeActions.CodeActionsRevertAsync(request, cancellationToken), nameof(CodeActionsRevertAsync));

    public Task<CodeActionsApplyResult> CodeActionsApplyAsync(CodeActionsApplyRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => codeActions.CodeActionsApplyAsync(request, cancellationToken), nameof(CodeActionsApplyAsync));

    public Task<BuildSolutionResult> BuildSolutionAsync(BuildSolutionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.BuildSolutionAsync(request, cancellationToken), nameof(BuildSolutionAsync));

    public Task<BuildSolutionResult> BuildProjectAsync(BuildProjectRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.BuildProjectAsync(request, cancellationToken), nameof(BuildProjectAsync));

    public Task<BuildStatusInfo> BuildCancelAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => build.BuildCancelAsync(cancellationToken), nameof(BuildCancelAsync));

    public Task<BuildSolutionResult> CleanSolutionAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => build.CleanSolutionAsync(cancellationToken), nameof(CleanSolutionAsync));

    public Task<BuildSolutionResult> RebuildSolutionAsync(BuildSolutionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.RebuildSolutionAsync(request, cancellationToken), nameof(RebuildSolutionAsync));

    public Task<BuildStatusInfo> BuildStatusAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => build.BuildStatusAsync(cancellationToken), nameof(BuildStatusAsync));

    public Task<BuildConfigurationInfo> BuildConfigurationGetAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => build.BuildConfigurationGetAsync(cancellationToken), nameof(BuildConfigurationGetAsync));

    public Task<BuildConfigurationInfo> BuildConfigurationSetAsync(BuildConfigurationSetRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.BuildConfigurationSetAsync(request, cancellationToken), nameof(BuildConfigurationSetAsync));

    public Task<ErrorListResult> ErrorsListAsync(ErrorListRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.ErrorsListAsync(request, cancellationToken), nameof(ErrorsListAsync));

    public Task<TaskListResult> TaskListGetAsync(TaskListRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.TaskListGetAsync(request, cancellationToken), nameof(TaskListGetAsync));

    public Task<TaskListMutationResult> TaskListAddAsync(TaskListAddRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.TaskListAddAsync(request, cancellationToken), nameof(TaskListAddAsync));

    public Task<TaskListMutationResult> TaskListRemoveAsync(TaskListMutationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.TaskListRemoveAsync(request, cancellationToken), nameof(TaskListRemoveAsync));

    public Task<TaskListMutationResult> TaskListSetCheckedAsync(TaskListSetCheckedRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.TaskListSetCheckedAsync(request, cancellationToken), nameof(TaskListSetCheckedAsync));

    public Task<OutputReadResult> OutputReadAsync(OutputReadRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.OutputReadAsync(request, cancellationToken), nameof(OutputReadAsync));

    public Task<OutputPaneListResult> OutputListPanesAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => build.OutputListPanesAsync(cancellationToken), nameof(OutputListPanesAsync));

    public Task<OutputReadResult> OutputClearAsync(OutputPaneRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.OutputClearAsync(request, cancellationToken), nameof(OutputClearAsync));

    public Task<OutputReadResult> OutputWriteAsync(OutputWriteRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => build.OutputWriteAsync(request, cancellationToken), nameof(OutputWriteAsync));

    public Task<DebuggerStateInfo> DebugStatusAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugStatusAsync(cancellationToken), nameof(DebugStatusAsync));

    public Task<NetVsMcp.Contracts.Debugging.DebugExceptionResult> DebugExceptionAsync(NetVsMcp.Contracts.Debugging.DebugExceptionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugExceptionAsync(request, cancellationToken), nameof(DebugExceptionAsync));
    public Task<NetVsMcp.Contracts.Debugging.DebugRunToResult> DebugRunToAsync(NetVsMcp.Contracts.Debugging.DebugRunToRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugRunToAsync(request, cancellationToken), nameof(DebugRunToAsync));
    public Task<NetVsMcp.Contracts.Debugging.DebugSourceEvidenceResult> DebugSourceEvidenceAsync(NetVsMcp.Contracts.Debugging.DebugSourceEvidenceRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugSourceEvidenceAsync(request, cancellationToken), nameof(DebugSourceEvidenceAsync));
    public Task<NetVsMcp.Contracts.Debugging.BreakpointDiagnosticsResult> BreakpointDiagnosticsAsync(NetVsMcp.Contracts.Debugging.BreakpointDiagnosticsRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.BreakpointDiagnosticsAsync(request, cancellationToken), nameof(BreakpointDiagnosticsAsync));

    public Task<HotReloadApplyResult> DebugHotReloadApplyAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugHotReloadApplyAsync(cancellationToken), nameof(DebugHotReloadApplyAsync));

    public Task<DebuggerStateInfo> DebugGetModeAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugGetModeAsync(cancellationToken), nameof(DebugGetModeAsync));

    public Task<DebuggerStateInfo> DebugStartAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugStartAsync(cancellationToken), nameof(DebugStartAsync));

    public Task<DebuggerStateInfo> DebugStartWithoutDebuggingAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugStartWithoutDebuggingAsync(cancellationToken), nameof(DebugStartWithoutDebuggingAsync));

    public Task<DebuggerStateInfo> DebugRestartAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugRestartAsync(cancellationToken), nameof(DebugRestartAsync));

    public Task<DebuggerStateInfo> DebugStopAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugStopAsync(cancellationToken), nameof(DebugStopAsync));

    public Task<DebuggerStateInfo> DebugContinueAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugContinueAsync(cancellationToken), nameof(DebugContinueAsync));

    public Task<DebuggerStateInfo> DebugBreakAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugBreakAsync(cancellationToken), nameof(DebugBreakAsync));

    public Task<DebuggerStateInfo> DebugStepAsync(DebugStepRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugStepAsync(request, cancellationToken), nameof(DebugStepAsync));

    public Task<BreakpointInfo> BreakpointSetAsync(BreakpointSetRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.BreakpointSetAsync(request, cancellationToken), nameof(BreakpointSetAsync));

    public Task<TracepointRemoveResult> TracepointRemoveAsync(TracepointRemoveRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.TracepointRemoveAsync(request, cancellationToken), nameof(TracepointRemoveAsync));

    public Task<TracepointResultsClearResult> TracepointResultsClearAsync(TracepointResultsClearRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.TracepointResultsClearAsync(request, cancellationToken), nameof(TracepointResultsClearAsync));

    public Task<TracepointResultsResult> TracepointResultsAsync(TracepointResultsRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.TracepointResultsAsync(request, cancellationToken), nameof(TracepointResultsAsync));

    public Task<BreakpointListResult> BreakpointListAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.BreakpointListAsync(cancellationToken), nameof(BreakpointListAsync));

    public Task<BreakpointRemoveResult> BreakpointRemoveAsync(BreakpointRemoveRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.BreakpointRemoveAsync(request, cancellationToken), nameof(BreakpointRemoveAsync));

    public Task<BreakpointEnableResult> BreakpointEnableAsync(BreakpointEnableRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.BreakpointEnableAsync(request, cancellationToken), nameof(BreakpointEnableAsync));

    public Task<CallStackResult> DebugGetCallstackAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugGetCallstackAsync(cancellationToken), nameof(DebugGetCallstackAsync));

    public Task<CallStackResult> DebugGetCallstackWithOptionsAsync(CallStackRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugGetCallstackWithOptionsAsync(request, cancellationToken), nameof(DebugGetCallstackWithOptionsAsync));

    public Task<LocalsResult> DebugGetLocalsAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugGetLocalsAsync(cancellationToken), nameof(DebugGetLocalsAsync));

    public Task<DebugSelectFrameResult> DebugSelectFrameAsync(DebugSelectFrameRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugSelectFrameAsync(request, cancellationToken), nameof(DebugSelectFrameAsync));

    public Task<DebugFrameInspectionResult> DebugExpandAsync(NetVsMcp.Contracts.Debugging.DebugFrameInspectionRequest request, CancellationToken cancellationToken)
    {
        if (request.Expansion is null || string.IsNullOrWhiteSpace(request.ExpectedStopId) || !request.ExpectedGeneration.HasValue)
            throw new ArgumentException("Expansion requires a stopId and generation from the current pause.");
        return InvokeAsync(() => debugger.DebugInspectStoppedFrameAsync(request, cancellationToken), nameof(DebugExpandAsync));
    }

    public Task<DebugFrameInspectionResult> DebugInspectStoppedFrameAsync(NetVsMcp.Contracts.Debugging.DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugInspectStoppedFrameAsync(request, cancellationToken), nameof(DebugInspectStoppedFrameAsync));

    public Task<DebugFrameInspectionResult> DebugInspectThreadFrameAsync(NetVsMcp.Contracts.Debugging.DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugInspectThreadFrameAsync(request, cancellationToken), nameof(DebugInspectThreadFrameAsync));

    public Task<DebugFrameInspectionResult> DebugInspectFrameAsync(NetVsMcp.Contracts.Debugging.DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugInspectFrameAsync(request, cancellationToken), nameof(DebugInspectFrameAsync));

    public Task<EvaluateExpressionResult> DebugEvaluateAsync(EvaluateExpressionRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugEvaluateAsync(request, cancellationToken), nameof(DebugEvaluateAsync));

    public Task<DebugSetVariableResult> DebugSetVariableAsync(DebugSetVariableRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugSetVariableAsync(request, cancellationToken), nameof(DebugSetVariableAsync));

    public Task<WatchOperationResult> WatchAddAsync(WatchAddRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.WatchAddAsync(request, cancellationToken), nameof(WatchAddAsync));

    public Task<WatchOperationResult> WatchRemoveAsync(WatchRemoveRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.WatchRemoveAsync(request, cancellationToken), nameof(WatchRemoveAsync));

    public Task<WatchListResult> WatchListAsync(WatchListRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.WatchListAsync(request, cancellationToken), nameof(WatchListAsync));

    public Task<DebugThreadListResult> DebugGetThreadsAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugGetThreadsAsync(cancellationToken), nameof(DebugGetThreadsAsync));

    public Task<NetVsMcp.Contracts.Debugging.ModuleListResult> ModuleListAsync(NetVsMcp.Contracts.Debugging.ModuleListRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ModuleListAsync(request, cancellationToken), nameof(ModuleListAsync));

    public Task<DebuggedProcessListResult> ProcessListDebuggedAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ProcessListDebuggedAsync(cancellationToken), nameof(ProcessListDebuggedAsync));

    public Task<LocalProcessListResult> ProcessListLocalAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ProcessListLocalAsync(cancellationToken), nameof(ProcessListLocalAsync));

    public Task<DebugAttachResult> DebugAttachAsync(DebugAttachRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.DebugAttachAsync(request, cancellationToken), nameof(DebugAttachAsync));

    public Task<ProcessDetachResult> ProcessDetachAsync(ProcessDetachRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ProcessDetachAsync(request, cancellationToken), nameof(ProcessDetachAsync));

    public Task<ProcessTerminateResult> ProcessTerminateAsync(ProcessTerminateRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ProcessTerminateAsync(request, cancellationToken), nameof(ProcessTerminateAsync));

    public Task<ThreadSwitchResult> ThreadSwitchAsync(ThreadSwitchRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ThreadSwitchAsync(request, cancellationToken), nameof(ThreadSwitchAsync));

    public Task<ThreadSetFrozenResult> ThreadSetFrozenAsync(ThreadSetFrozenRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ThreadSetFrozenAsync(request, cancellationToken), nameof(ThreadSetFrozenAsync));

    public Task<ThreadCallStackResult> ThreadGetCallstackAsync(ThreadCallStackRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ThreadGetCallstackAsync(request, cancellationToken), nameof(ThreadGetCallstackAsync));

    public Task<ImmediateExecuteResult> ImmediateExecuteAsync(ImmediateExecuteRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ImmediateExecuteAsync(request, cancellationToken), nameof(ImmediateExecuteAsync));

    public Task<ExceptionSettingsResult> ExceptionSettingsGetAsync(ExceptionSettingsRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ExceptionSettingsGetAsync(request, cancellationToken), nameof(ExceptionSettingsGetAsync));

    public Task<ExceptionSettingsResult> ExceptionSettingsSetAsync(ExceptionSettingsRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ExceptionSettingsSetAsync(request, cancellationToken), nameof(ExceptionSettingsSetAsync));

    public Task<ParallelStacksResult> ParallelStacksAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ParallelStacksAsync(cancellationToken), nameof(ParallelStacksAsync));

    public Task<ParallelWatchResult> ParallelWatchAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => debugger.ParallelWatchAsync(cancellationToken), nameof(ParallelWatchAsync));

    public Task<AutomationResult> ConsoleReadAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.ConsoleReadAsync(request, cancellationToken), nameof(ConsoleReadAsync));

    public Task<AutomationResult> DiagnosticsBindingErrorsAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.DiagnosticsBindingErrorsAsync(request, cancellationToken), nameof(DiagnosticsBindingErrorsAsync));

    public Task<AutomationResult> ConsoleSendAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.ConsoleSendAsync(request, cancellationToken), nameof(ConsoleSendAsync));

    public Task<AutomationResult> ConsoleGetInfoAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.ConsoleGetInfoAsync(request, cancellationToken), nameof(ConsoleGetInfoAsync));

    public Task<AutomationResult> UiCaptureWindowAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiCaptureWindowAsync(request, cancellationToken), nameof(UiCaptureWindowAsync));

    public Task<AutomationResult> UiCaptureRegionAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiCaptureRegionAsync(request, cancellationToken), nameof(UiCaptureRegionAsync));

    public Task<AutomationResult> UiSnapshotAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiSnapshotAsync(request, cancellationToken), nameof(UiSnapshotAsync));

    public Task<AutomationResult> UiGetTreeAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiGetTreeAsync(request, cancellationToken), nameof(UiGetTreeAsync));

    public Task<AutomationResult> UiFindElementsAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiFindElementsAsync(request, cancellationToken), nameof(UiFindElementsAsync));

    public Task<AutomationResult> UiGetElementAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiGetElementAsync(request, cancellationToken), nameof(UiGetElementAsync));

    public Task<AutomationResult> UiClickAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiClickAsync(request, cancellationToken), nameof(UiClickAsync));

    public Task<AutomationResult> UiDoubleClickAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiDoubleClickAsync(request, cancellationToken), nameof(UiDoubleClickAsync));

    public Task<AutomationResult> UiRightClickAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiRightClickAsync(request, cancellationToken), nameof(UiRightClickAsync));

    public Task<AutomationResult> UiDragAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiDragAsync(request, cancellationToken), nameof(UiDragAsync));

    public Task<AutomationResult> UiSetValueAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiSetValueAsync(request, cancellationToken), nameof(UiSetValueAsync));

    public Task<AutomationResult> UiInvokeAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiInvokeAsync(request, cancellationToken), nameof(UiInvokeAsync));

    public Task<AutomationResult> UiSendKeysAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiSendKeysAsync(request, cancellationToken), nameof(UiSendKeysAsync));

    public Task<AutomationResult> UiWaitForElementAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiWaitForElementAsync(request, cancellationToken), nameof(UiWaitForElementAsync));

    public Task<AutomationResult> UiWaitIdleAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.UiWaitIdleAsync(request, cancellationToken), nameof(UiWaitIdleAsync));

    public Task<AutomationResult> WebConnectAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebConnectAsync(request, cancellationToken), nameof(WebConnectAsync));

    public Task<AutomationResult> WebDisconnectAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebDisconnectAsync(request, cancellationToken), nameof(WebDisconnectAsync));

    public Task<AutomationResult> WebStatusAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebStatusAsync(request, cancellationToken), nameof(WebStatusAsync));

    public Task<AutomationResult> WebNavigateAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebNavigateAsync(request, cancellationToken), nameof(WebNavigateAsync));

    public Task<AutomationResult> WebScreenshotAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebScreenshotAsync(request, cancellationToken), nameof(WebScreenshotAsync));

    public Task<AutomationResult> WebDomGetAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebDomGetAsync(request, cancellationToken), nameof(WebDomGetAsync));

    public Task<AutomationResult> WebDomQueryAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebDomQueryAsync(request, cancellationToken), nameof(WebDomQueryAsync));

    public Task<AutomationResult> WebConsoleAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebConsoleAsync(request, cancellationToken), nameof(WebConsoleAsync));

    public Task<AutomationResult> WebJsExecuteAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebJsExecuteAsync(request, cancellationToken), nameof(WebJsExecuteAsync));

    public Task<AutomationResult> WebBlazorInspectAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebBlazorInspectAsync(request, cancellationToken), nameof(WebBlazorInspectAsync));

    public Task<AutomationResult> WebBlazorWaitReadyAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebBlazorWaitReadyAsync(request, cancellationToken), nameof(WebBlazorWaitReadyAsync));

    public Task<AutomationResult> WebBlazorGetComponentsAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebBlazorGetComponentsAsync(request, cancellationToken), nameof(WebBlazorGetComponentsAsync));

    public Task<AutomationResult> WebBlazorGetStateAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebBlazorGetStateAsync(request, cancellationToken), nameof(WebBlazorGetStateAsync));

    public Task<AutomationResult> WebBlazorTriggerEventAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebBlazorTriggerEventAsync(request, cancellationToken), nameof(WebBlazorTriggerEventAsync));

    public Task<AutomationResult> WebBlazorInspectCircuitAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebBlazorInspectCircuitAsync(request, cancellationToken), nameof(WebBlazorInspectCircuitAsync));

    public Task<AutomationResult> WebBlazorInspectWasmAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebBlazorInspectWasmAsync(request, cancellationToken), nameof(WebBlazorInspectWasmAsync));

    public Task<AutomationResult> WebNetworkAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebNetworkAsync(request, cancellationToken), nameof(WebNetworkAsync));

    public Task<AutomationResult> WebElementClickAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebElementClickAsync(request, cancellationToken), nameof(WebElementClickAsync));

    public Task<AutomationResult> WebElementSetValueAsync(AutomationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => automation.WebElementSetValueAsync(request, cancellationToken), nameof(WebElementSetValueAsync));

    public Task<SolutionInfoResult> SolutionInfoAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.SolutionInfoAsync(cancellationToken), nameof(SolutionInfoAsync));

    public Task<SolutionInfoResult> SolutionOpenAsync(SolutionOpenRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.SolutionOpenAsync(request, cancellationToken), nameof(SolutionOpenAsync));

    public Task<SolutionInfoResult> SolutionCloseAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.SolutionCloseAsync(cancellationToken), nameof(SolutionCloseAsync));

    public Task<ProjectListResult> ProjectListAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.ProjectListAsync(cancellationToken), nameof(ProjectListAsync));

    public Task<ProjectInfo> SolutionAddProjectAsync(SolutionAddProjectRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.SolutionAddProjectAsync(request, cancellationToken), nameof(SolutionAddProjectAsync));

    public Task<ProjectInfo> SolutionRemoveProjectAsync(ProjectInfoRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.SolutionRemoveProjectAsync(request, cancellationToken), nameof(SolutionRemoveProjectAsync));

    public Task<ProjectInfo?> ProjectInfoAsync(ProjectInfoRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.ProjectInfoAsync(request, cancellationToken), nameof(ProjectInfoAsync));

    public Task<ProjectInfo> ProjectAddFileAsync(ProjectFileRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.ProjectAddFileAsync(request, cancellationToken), nameof(ProjectAddFileAsync));

    public Task<ProjectFileResult> ProjectRemoveFileAsync(ProjectFileRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.ProjectRemoveFileAsync(request, cancellationToken), nameof(ProjectRemoveFileAsync));

    public Task<ProjectReferenceResult> ProjectAddReferenceAsync(ProjectReferenceRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.ProjectAddReferenceAsync(request, cancellationToken), nameof(ProjectAddReferenceAsync));

    public Task<ProjectReferenceResult> ProjectRemoveReferenceAsync(ProjectReferenceRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.ProjectRemoveReferenceAsync(request, cancellationToken), nameof(ProjectRemoveReferenceAsync));

    public Task<StartupProjectResult> StartupProjectGetAsync(CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.StartupProjectGetAsync(cancellationToken), nameof(StartupProjectGetAsync));

    public Task<StartupProjectResult> StartupProjectSetAsync(StartupProjectSetRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.StartupProjectSetAsync(request, cancellationToken), nameof(StartupProjectSetAsync));

    public Task<TestOperationResult> TestDiscoverAsync(TestDiscoverRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.TestDiscoverAsync(request, cancellationToken), nameof(TestDiscoverAsync));

    public Task<TestOperationResult> TestRunAsync(TestRunRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.TestRunAsync(request, cancellationToken), nameof(TestRunAsync));

    public Task<TestDebugResult> TestDebugAsync(TestDebugRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.TestDebugAsync(request, cancellationToken), nameof(TestDebugAsync));

    public Task<TestDebugResult> TestDebugOwnedAsync(TestDebugRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.TestDebugAsync(request, cancellationToken), nameof(TestDebugOwnedAsync));

    public Task<TestOperationResult> TestResultsAsync(TestResultsRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.TestResultsAsync(request, cancellationToken), nameof(TestResultsAsync));
    public Task<NetVsMcp.Contracts.Testing.TestResultPage> TestResultsPageAsync(NetVsMcp.Contracts.Testing.TestResultsPageRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.TestResultsPageAsync(request, cancellationToken), nameof(TestResultsPageAsync));

    public Task<PackageRestoreResult> PackageRestoreAsync(PackageRestoreRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.PackageRestoreAsync(request, cancellationToken), nameof(PackageRestoreAsync));

    public Task<NugetListResult> NugetListAsync(NugetListRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.NugetListAsync(request, cancellationToken), nameof(NugetListAsync));

    public Task<NugetSearchResult> NugetSearchAsync(NugetSearchRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.NugetSearchAsync(request, cancellationToken), nameof(NugetSearchAsync));

    public Task<NugetMutationResult> NugetInstallAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.NugetInstallAsync(request, cancellationToken), nameof(NugetInstallAsync));

    public Task<NugetMutationResult> NugetUpdateAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.NugetUpdateAsync(request, cancellationToken), nameof(NugetUpdateAsync));

    public Task<NugetMutationResult> NugetUninstallAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) =>
        InvokeAsync(() => solution.NugetUninstallAsync(request, cancellationToken), nameof(NugetUninstallAsync));

    // Uniform exception-handling boundary: the delegate methods below forward
    // straight into a capability service with no local try/catch. Without this, an unexpected
    // exception (COMException, NullReferenceException from a stale DTE reference, etc.) would
    // propagate out of the target object that StreamJsonRpc invokes and cross the wire as a
    // default-serialized fault - noisy, inconsistent with the structured ToolResponseWire.Fail(...)
    // shape the 3 legacy methods above return, and unlogged on the VSIX side. Routing every
    // delegate through this single helper means a new tool method gets the same protection for
    // free, without every capability author needing to remember to catch locally.
    private async Task<T> InvokeAsync<T>(Func<Task<T>> operation, string rpcMethodName)
    {
        try
        {
            using var mutation = NetVsMcp.Broker.Services.CoordinatedSessionRpc.IsReadOnly(rpcMethodName)
                ? null : mutations.Enter("local", rpcMethodName);
            return await operation().ConfigureAwait(false);
        }
        catch (NetVsMcp.Broker.Services.SessionMutationConflictException ex)
        { throw new LocalRpcException(ex.Message) { ErrorCode = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.MutationConflict }; }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (StaleDebugContextException ex)
        { throw new LocalRpcException(ex.Message) { ErrorCode = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.StaleDebuggerContext }; }
        catch (StaleActionException ex)
        { throw new LocalRpcException(ex.Message) { ErrorCode = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.StaleAction }; }
        catch (HistoryUnavailableException ex)
        { throw new LocalRpcException(ex.Message) { ErrorCode = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.HistoryUnavailable }; }
        catch (InspectionUnavailableException ex)
        { throw new LocalRpcException(ex.Message) { ErrorCode = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.InspectionUnavailable }; }
        catch (ArgumentException ex)
        { throw new LocalRpcException(ex.Message) { ErrorCode = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.InvalidRequest }; }
        // A missing file or a debugger in the wrong mode is the caller's to correct, not an RPC failure.
        catch (Exception ex) when (ex is System.IO.FileNotFoundException or System.IO.DirectoryNotFoundException or InvalidDebuggerStateException)
        { throw new LocalRpcException(ex.Message) { ErrorCode = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.InvalidRequest }; }
        catch (NotSupportedException ex)
        { throw new LocalRpcException(ex.Message) { ErrorCode = NetVsMcp.Contracts.Protocol.VsRpcErrorCodes.FeatureUnavailable }; }
        catch (Exception ex)
        {
            Trace.WriteLine($"NetVsMcp: RPC method '{rpcMethodName}' threw {ex.GetType().Name}: {ex.Message}");
            throw new LocalRpcException($"NetVsMcp VSIX: '{rpcMethodName}' failed: {ex.Message}")
            {
                ErrorCode = VsCapabilityRpcErrorCodes.UnhandledCapabilityException,
            };
        }
    }

    private static string FormatSymbolLabel(DocumentSymbolInfo symbol)
    {
        var scope = symbol.ContainingType ?? symbol.ContainingNamespace;
        var qualifiedName = string.IsNullOrWhiteSpace(scope)
            ? symbol.Name
            : $"{scope}.{symbol.Name}";

        return $"{qualifiedName} ({symbol.Kind}) {symbol.File}:{symbol.Line}:{symbol.Column}";
    }

}
