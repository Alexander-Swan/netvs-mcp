using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Automation;
using NetVsMcp.Contracts.Build;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Ide;
using NetVsMcp.Contracts.Interfaces;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Testing;
using NetVsMcp.Contracts.Projects;

namespace NetVsMcp.Broker.Tests;

public sealed class BrokerRegistrationRpcServiceTests
{
    [Fact]
    public async Task RegisterAsync_AddsSessionToRegistry()
    {
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(registry);

        var response = await service.RegisterAsync(
            CreateRegistration("vs-1", "NetVsMcp"),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.Single(registry.ListSessions());
        Assert.Equal("NetVsMcp", registry.ListSessions().Single().SolutionName);
    }

    [Fact]
    public async Task RegisterAsync_AddsSessionConnection_WhenConnectionIsAvailable()
    {
        var registry = new SessionRegistry();
        var connections = new VsSessionConnectionMap();
        var sessionConnection = new FakeVisualStudioSessionRpc();
        var service = new BrokerRegistrationRpcService(registry, connections, sessionConnection);

        var response = await service.RegisterAsync(
            CreateRegistration("vs-1", "NetVsMcp"),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.True(connections.TryGet("vs-1", out var connection));
        Assert.Same(sessionConnection, connection);
    }

    [Fact]
    public async Task RegisterAsync_RejectsIncompatibleProtocolVersion()
    {
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(registry);

        var response = await service.RegisterAsync(
            CreateRegistration("vs-1", "NetVsMcp") with { ProtocolVersion = "2.0" },
            CancellationToken.None);

        Assert.False(response.Success);
        Assert.Equal(ToolErrorCodes.ProtocolMismatch, response.Metadata!["error_code"]);
        Assert.Equal(VsRpcProtocol.CurrentVersion, response.Metadata["broker_protocol"]);
        Assert.Equal("https://github.com/Alexander-Swan/netvs-mcp/releases/latest", response.Metadata["download_url"]);
        Assert.True(response.Metadata.ContainsKey("broker_version"));
        Assert.Empty(registry.ListSessions());
    }

    [Fact]
    public async Task UpdateAsync_UpdatesExistingSession()
    {
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(registry);
        await service.RegisterAsync(CreateRegistration("vs-1", "OldName"), CancellationToken.None);

        var response = await service.UpdateAsync(
            new VsSessionUpdate(
                SessionId: "vs-1",
                SolutionName: "NewName",
                SolutionPath: @"C:\Code\NewName\NewName.slnx",
                ActiveDocument: "Services\\BrokerRuntime.cs",
                DebuggerMode: DebuggerMode.Break,
                IsActiveWindow: false,
                Capabilities: [VsCapability.Debugger]),
            CancellationToken.None);

        var session = registry.ListSessions().Single();
        Assert.True(response.Success);
        Assert.Equal("NewName", session.SolutionName);
        Assert.Equal(DebuggerMode.Break, session.DebuggerMode);
        Assert.Contains(VsCapability.Debugger, session.Capabilities);
    }

    [Fact]
    public async Task UpdateAsync_PreservesExistingSessionConnection()
    {
        var registry = new SessionRegistry();
        var connections = new VsSessionConnectionMap();
        var sessionConnection = new FakeVisualStudioSessionRpc();
        var service = new BrokerRegistrationRpcService(registry, connections, sessionConnection);
        await service.RegisterAsync(CreateRegistration("vs-1", "OldName"), CancellationToken.None);

        var response = await service.UpdateAsync(
            new VsSessionUpdate(
                SessionId: "vs-1",
                SolutionName: "NewName",
                SolutionPath: @"C:\Code\NewName\NewName.slnx",
                ActiveDocument: "Program.cs",
                DebuggerMode: DebuggerMode.Design,
                IsActiveWindow: true),
            CancellationToken.None);

        Assert.True(response.Success);
        Assert.True(connections.TryGet("vs-1", out var connection));
        Assert.Same(sessionConnection, connection);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsFailureForUnknownSession()
    {
        var service = new BrokerRegistrationRpcService(new SessionRegistry());

        var response = await service.UpdateAsync(
            new VsSessionUpdate(
                SessionId: "missing",
                SolutionName: "Missing",
                SolutionPath: null,
                ActiveDocument: null,
                DebuggerMode: DebuggerMode.Unknown,
                IsActiveWindow: false),
            CancellationToken.None);

        Assert.False(response.Success);
    }

    [Fact]
    public async Task HeartbeatAsync_RefreshesStaleSession()
    {
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(registry);
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);
        Assert.Equal(SessionHealth.Stale, registry.ListSessionStatuses(DateTimeOffset.UtcNow.AddMinutes(1)).Single().Health);

        var response = await service.HeartbeatAsync("vs-1", CancellationToken.None);

        Assert.True(response.Success);
        Assert.Equal(SessionHealth.Connected, registry.ListSessionStatuses().Single().Health);
    }

    [Fact]
    public async Task HeartbeatAsync_PreservesExistingSessionConnection()
    {
        var registry = new SessionRegistry();
        var connections = new VsSessionConnectionMap();
        var sessionConnection = new FakeVisualStudioSessionRpc();
        var service = new BrokerRegistrationRpcService(registry, connections, sessionConnection);
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);

        var response = await service.HeartbeatAsync("vs-1", CancellationToken.None);

        Assert.True(response.Success);
        Assert.True(connections.TryGet("vs-1", out var connection));
        Assert.Same(sessionConnection, connection);
    }

    [Fact]
    public async Task HeartbeatAsync_ReturnsFailureForUnknownSession()
    {
        var service = new BrokerRegistrationRpcService(new SessionRegistry());

        var response = await service.HeartbeatAsync("missing", CancellationToken.None);

        Assert.False(response.Success);
    }

    [Fact]
    public async Task UnregisterAsync_RemovesExistingSession()
    {
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(registry);
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);

        var response = await service.UnregisterAsync("vs-1", CancellationToken.None);

        Assert.True(response.Success);
        Assert.Empty(registry.ListSessions());
    }

    [Fact]
    public async Task UnregisterAsync_RemovesExistingSessionConnection()
    {
        var registry = new SessionRegistry();
        var connections = new VsSessionConnectionMap();
        var service = new BrokerRegistrationRpcService(
            registry,
            connections,
            new FakeVisualStudioSessionRpc());
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);

        var response = await service.UnregisterAsync("vs-1", CancellationToken.None);

        Assert.True(response.Success);
        Assert.False(connections.TryGet("vs-1", out _));
    }

    [Fact]
    public async Task UnregisterAsync_RequestsShutdown_WhenLastSessionIsRemovedAndShutdownIsAllowed()
    {
        var shutdownRequested = false;
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(
            registry,
            shutdownAllowed: () => true,
            requestShutdown: () => shutdownRequested = true);
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);

        var response = await service.UnregisterAsync("vs-1", CancellationToken.None);

        Assert.True(response.Success);
        Assert.True(shutdownRequested);
    }

    [Fact]
    public async Task UnregisterAsync_SkipsShutdown_WhenOtherSessionsRemainRegistered()
    {
        var shutdownRequested = false;
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(
            registry,
            shutdownAllowed: () => true,
            requestShutdown: () => shutdownRequested = true);
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);
        await service.RegisterAsync(CreateRegistration("vs-2", "Other"), CancellationToken.None);

        var response = await service.UnregisterAsync("vs-1", CancellationToken.None);

        Assert.True(response.Success);
        Assert.False(shutdownRequested);
    }

    [Fact]
    public async Task RemoveRegisteredConnections_RemovesConnectionsAndSessionsForDisconnectedPipe()
    {
        var registry = new SessionRegistry();
        var connections = new VsSessionConnectionMap();
        var service = new BrokerRegistrationRpcService(
            registry,
            connections,
            new FakeVisualStudioSessionRpc());
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);
        await service.RegisterAsync(CreateRegistration("vs-2", "Other"), CancellationToken.None);

        service.RemoveRegisteredConnections();

        Assert.False(connections.TryGet("vs-1", out _));
        Assert.False(connections.TryGet("vs-2", out _));
        Assert.Empty(registry.ListSessions());
    }

    [Fact]
    public async Task RemoveRegisteredConnections_RequestsShutdown_WhenNoSessionsRemain()
    {
        var shutdownRequested = false;
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(
            registry,
            shutdownAllowed: () => true,
            requestShutdown: () => shutdownRequested = true);
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);

        service.RemoveRegisteredConnections();

        Assert.True(shutdownRequested);
    }

    [Fact]
    public async Task UnregisterAsync_ReturnsFailureForUnknownSession()
    {
        var service = new BrokerRegistrationRpcService(new SessionRegistry());

        var response = await service.UnregisterAsync("missing", CancellationToken.None);

        Assert.False(response.Success);
    }

    [Fact]
    public async Task ShutdownAsync_ReturnsFailure_WhenShutdownIsNotAllowed()
    {
        var service = new BrokerRegistrationRpcService(new SessionRegistry());

        var response = await service.ShutdownAsync(CancellationToken.None);

        Assert.False(response.Success);
    }

    [Fact]
    public async Task ShutdownAsync_RequestsShutdown_WhenShutdownIsAllowed()
    {
        var shutdownRequested = false;
        var service = new BrokerRegistrationRpcService(
            new SessionRegistry(),
            shutdownAllowed: () => true,
            requestShutdown: () => shutdownRequested = true);

        var response = await service.ShutdownAsync(CancellationToken.None);

        Assert.True(response.Success);
        Assert.True(shutdownRequested);
    }

    [Fact]
    public async Task ShutdownAsync_SkipsShutdown_WhenSessionsRemainRegistered()
    {
        var shutdownRequested = false;
        var registry = new SessionRegistry();
        var service = new BrokerRegistrationRpcService(
            registry,
            shutdownAllowed: () => true,
            requestShutdown: () => shutdownRequested = true);
        await service.RegisterAsync(CreateRegistration("vs-1", "NetVsMcp"), CancellationToken.None);

        var response = await service.ShutdownAsync(CancellationToken.None);

        Assert.False(response.Success);
        Assert.False(shutdownRequested);
    }

    private static VsSessionRegistration CreateRegistration(string sessionId, string solutionName)
    {
        return new VsSessionRegistration(
            SessionId: sessionId,
            ProcessId: 1234,
            VisualStudioVersion: "18.0",
            Edition: "Enterprise",
            SolutionName: solutionName,
            SolutionPath: $@"C:\Code\{solutionName}\{solutionName}.slnx",
            ActiveDocument: "Program.cs",
            DebuggerMode: DebuggerMode.Design,
            IsActiveWindow: true,
            Capabilities: [VsCapability.Editor, VsCapability.Navigation]);
    }

    private sealed class FakeVisualStudioSessionRpc : IVisualStudioSessionRpc
    {
        public Task<TestOperationResult> TestExplorerDiscoverAsync(TestExplorerRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<TestOperationResult> TestExplorerRunAsync(TestExplorerRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> TestExplorerCancelAsync(TestExplorerRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<TestDebugResult> TestExplorerDebugAsync(TestExplorerRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebugFrameInspectionResult> DebugInspectStoppedFrameAsync(DebugFrameInspectionRequest request, CancellationToken cancellationToken) => DebugInspectFrameAsync(request, cancellationToken);

        public Task<DebugFrameInspectionResult> DebugInspectThreadFrameAsync(DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
            DebugInspectFrameAsync(request, cancellationToken);

        public Task<DebugFrameInspectionResult> DebugInspectFrameAsync(DebugFrameInspectionRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<DebugSelectFrameResult> DebugSelectFrameAsync(DebugSelectFrameRequest request, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
        public Task<DebugFrameInspectionResult> DebugExpandAsync(DebugFrameInspectionRequest request, CancellationToken cancellationToken) => DebugInspectStoppedFrameAsync(request, cancellationToken);
        public Task<VsSessionEventSnapshot> SessionSnapshotAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<DocumentDiagnosticsResult> DocumentDiagnosticsAsync(DocumentDiagnosticsRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<TestResultPage> TestResultsPageAsync(TestResultsPageRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<SessionCapabilityReport> SessionCapabilitiesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<ToolResponse<VsSessionInfo>> GetStatusAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<ToolResponse<string?>> GetActiveDocumentAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<ToolResponse<IReadOnlyCollection<string>>> ListDocumentSymbolsAsync(
            string documentPath,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<DocumentListResult> DocumentListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DocumentCloseResult> DocumentCloseAsync(DocumentCloseRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<TextSearchResult> EditorFindAsync(EditorFindRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<TextSearchResult> FindInFilesAsync(FindInFilesRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ExecuteCommandResult> ExecuteCommandAsync(ExecuteCommandRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<WindowListResult> WindowListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<WindowActivateResult> WindowActivateAsync(WindowActivateRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ToolWindowResult> ToolWindowShowAsync(ToolWindowRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ToolWindowResult> ToolWindowHideAsync(ToolWindowRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DocumentReadResult> DocumentReadAsync(DocumentReadRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<EditorDocumentInfo> DocumentOpenAsync(DocumentOpenRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SelectionInfo?> SelectionGetAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DocumentMutationResult> DocumentWriteAsync(DocumentWriteRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DocumentMutationResult> DocumentSaveAsync(DocumentSaveRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DocumentMutationResult> EditorInsertAsync(EditorInsertRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DocumentMutationResult> EditorReplaceAsync(EditorReplaceRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<EditorDocumentInfo> EditorGotoLineAsync(EditorGotoLineRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SelectionInfo> SelectionSetAsync(SelectionSetRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DocumentCleanupResult> DocumentCleanupAsync(DocumentCleanupRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<EditPreviewResult> EditPreviewAsync(EditPreviewRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<EditDecisionResult> EditApproveAsync(EditDecisionRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<EditDecisionResult> EditRejectAsync(EditDecisionRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<PendingEditListResult> EditListPendingAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SolutionInfoResult> SolutionInfoAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SolutionInfoResult> SolutionOpenAsync(SolutionOpenRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SolutionInfoResult> SolutionCloseAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProjectListResult> ProjectListAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProjectInfo> SolutionAddProjectAsync(SolutionAddProjectRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProjectInfo> SolutionRemoveProjectAsync(ProjectInfoRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProjectInfo?> ProjectInfoAsync(ProjectInfoRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProjectInfo> ProjectAddFileAsync(ProjectFileRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProjectFileResult> ProjectRemoveFileAsync(ProjectFileRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProjectReferenceResult> ProjectAddReferenceAsync(ProjectReferenceRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProjectReferenceResult> ProjectRemoveReferenceAsync(ProjectReferenceRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<StartupProjectResult> StartupProjectGetAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<StartupProjectResult> StartupProjectSetAsync(StartupProjectSetRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<TestOperationResult> TestDiscoverAsync(TestDiscoverRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<TestOperationResult> TestRunAsync(TestRunRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<BreakpointDiagnosticsResult> BreakpointDiagnosticsAsync(BreakpointDiagnosticsRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<DebugSourceEvidenceResult> DebugSourceEvidenceAsync(DebugSourceEvidenceRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<DebugRunToResult> DebugRunToAsync(DebugRunToRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebugExceptionResult> DebugExceptionAsync(DebugExceptionRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<TestDebugResult> TestDebugOwnedAsync(TestDebugRequest request, CancellationToken cancellationToken) => TestDebugAsync(request, cancellationToken);

        public Task<TestDebugResult> TestDebugAsync(TestDebugRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<TestOperationResult> TestResultsAsync(TestResultsRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<GoToDefinitionResult> CodeGoToDefinitionAsync(CodePositionRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<FindReferencesResult> CodeFindReferencesAsync(CodePositionRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<FindImplementationsResult> CodeFindImplementationsAsync(CodePositionRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CodeWorkspaceSymbolsResult> CodeWorkspaceSymbolsAsync(CodeWorkspaceSymbolsRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<RenameSymbolPreviewResult> CodeRenameSymbolPreviewAsync(RenameSymbolRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<RenameSymbolApplyResult> CodeRenameSymbolApplyAsync(RenameSymbolRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CallHierarchyResult> CallHierarchyGetAsync(CallHierarchyRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CodeActionsListResult> CodeActionsListAsync(CodeActionsListRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<CodeActionsApplyResult> CodeActionsRevertAsync(CodeActionRecoveryRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<CodeActionsApplyResult> CodeActionsPreviewAsync(CodeActionsApplyRequest request, CancellationToken cancellationToken) => CodeActionsApplyVerifiedAsync(request, cancellationToken);

        public Task<CodeActionsApplyResult> CodeActionsApplyVerifiedAsync(CodeActionsApplyRequest request, CancellationToken cancellationToken) => CodeActionsApplyAsync(request, cancellationToken);

        public Task<CodeActionsApplyResult> CodeActionsApplyAsync(CodeActionsApplyRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<HotReloadApplyResult> DebugHotReloadApplyAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<PackageRestoreResult> PackageRestoreAsync(PackageRestoreRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<NugetListResult> NugetListAsync(NugetListRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<BuildSolutionResult> BuildSolutionAsync(
            BuildSolutionRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<BuildStatusInfo> BuildStatusAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<BuildConfigurationInfo> BuildConfigurationGetAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ErrorListResult> ErrorsListAsync(
            ErrorListRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TaskListResult> TaskListGetAsync(
            TaskListRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TaskListMutationResult> TaskListAddAsync(
            TaskListAddRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TaskListMutationResult> TaskListRemoveAsync(
            TaskListMutationRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TaskListMutationResult> TaskListSetCheckedAsync(
            TaskListSetCheckedRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<OutputReadResult> OutputReadAsync(
            OutputReadRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<OutputPaneListResult> OutputListPanesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<OutputReadResult> OutputClearAsync(OutputPaneRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<OutputReadResult> OutputWriteAsync(OutputWriteRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebuggerStateInfo> DebugStatusAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<DebuggerStateInfo> DebugGetModeAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<DebuggerStateInfo> DebugStartAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<DebuggerStateInfo> DebugStartWithoutDebuggingAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebuggerStateInfo> DebugRestartAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebuggerStateInfo> DebugStopAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<DebuggerStateInfo> DebugContinueAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<DebuggerStateInfo> DebugBreakAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<DebuggerStateInfo> DebugStepAsync(
            DebugStepRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<BreakpointInfo> BreakpointSetAsync(
            BreakpointSetRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<TracepointRemoveResult> TracepointRemoveAsync(TracepointRemoveRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new TracepointRemoveResult(0, 0));

        public Task<TracepointResultsClearResult> TracepointResultsClearAsync(TracepointResultsClearRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new TracepointResultsClearResult(0, 0, 0));

        public Task<TracepointResultsResult> TracepointResultsAsync(TracepointResultsRequest request, CancellationToken cancellationToken) =>
            Task.FromResult(new TracepointResultsResult(request.Name, "notCollected", Array.Empty<TracepointRecord>(), 0, false, false, "Test session"));

        public Task<BreakpointListResult> BreakpointListAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<BreakpointGroupOperationResult> BreakpointGroupMutateAsync(BreakpointGroupMutationRequest request, CancellationToken cancellationToken)
        {
            throw (StreamJsonRpc.RemoteMethodNotFoundException)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(StreamJsonRpc.RemoteMethodNotFoundException));
        }

        public Task<BreakpointRemoveResult> BreakpointRemoveAsync(
            BreakpointRemoveRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<BreakpointEnableResult> BreakpointEnableAsync(
            BreakpointEnableRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<CallStackResult> DebugGetCallstackAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<CallStackResult> DebugGetCallstackWithOptionsAsync(CallStackRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<LocalsResult> DebugGetLocalsAsync(CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<EvaluateExpressionResult> DebugEvaluateAsync(
            EvaluateExpressionRequest request,
            CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        public Task<ModuleListResult> ModuleListAsync(ModuleListRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebuggedProcessListResult> ProcessListDebuggedAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<LocalProcessListResult> ProcessListLocalAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebugSetVariableResult> DebugSetVariableAsync(DebugSetVariableRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebugAttachResult> DebugAttachAsync(DebugAttachRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProcessDetachResult> ProcessDetachAsync(ProcessDetachRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ProcessTerminateResult> ProcessTerminateAsync(ProcessTerminateRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<NugetSearchResult> NugetSearchAsync(NugetSearchRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<NugetMutationResult> NugetInstallAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<NugetMutationResult> NugetUpdateAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<NugetMutationResult> NugetUninstallAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<BuildSolutionResult> BuildProjectAsync(BuildProjectRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<BuildStatusInfo> BuildCancelAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<BuildSolutionResult> CleanSolutionAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<BuildSolutionResult> RebuildSolutionAsync(BuildSolutionRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<BuildConfigurationInfo> BuildConfigurationSetAsync(BuildConfigurationSetRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<WatchOperationResult> WatchAddAsync(WatchAddRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<WatchOperationResult> WatchRemoveAsync(WatchRemoveRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<WatchListResult> WatchListAsync(WatchListRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DebugThreadListResult> DebugGetThreadsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ThreadSwitchResult> ThreadSwitchAsync(ThreadSwitchRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ThreadSetFrozenResult> ThreadSetFrozenAsync(ThreadSetFrozenRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ThreadCallStackResult> ThreadGetCallstackAsync(ThreadCallStackRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ImmediateExecuteResult> ImmediateExecuteAsync(ImmediateExecuteRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ExceptionSettingsResult> ExceptionSettingsGetAsync(ExceptionSettingsRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ExceptionSettingsResult> ExceptionSettingsSetAsync(ExceptionSettingsRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ParallelStacksResult> ParallelStacksAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<ParallelWatchResult> ParallelWatchAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<AutomationResult> ConsoleReadAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> DiagnosticsBindingErrorsAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> ConsoleSendAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> ConsoleGetInfoAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiCaptureWindowAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiCaptureRegionAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiSnapshotAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiGetTreeAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiFindElementsAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiGetElementAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiClickAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiDoubleClickAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiRightClickAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiDragAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiSetValueAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiInvokeAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiSendKeysAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiWaitForElementAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> UiWaitIdleAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebConnectAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebDisconnectAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebStatusAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebNavigateAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebScreenshotAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebDomGetAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebDomQueryAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebConsoleAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebJsExecuteAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebBlazorInspectAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebBlazorWaitReadyAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebBlazorGetComponentsAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebBlazorGetStateAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebBlazorTriggerEventAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebBlazorInspectCircuitAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebBlazorInspectWasmAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebNetworkAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebElementClickAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<AutomationResult> WebElementSetValueAsync(AutomationRequest request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
