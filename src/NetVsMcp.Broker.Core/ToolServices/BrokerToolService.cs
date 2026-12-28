using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Analytics;
using NetVsMcp.Contracts.Automation;
using NetVsMcp.Contracts.Build;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Diagnostics;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Guides;
using NetVsMcp.Contracts.Ide;
using NetVsMcp.Contracts.Logging;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Projects;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Testing;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices;

// Aggregates feature services for internal callers; MCP registers the features directly.
internal sealed class BrokerToolService : BrokerToolServiceBase
{
    internal static IReadOnlyList<Type> ToolTypes { get; } = [typeof(Actions.ActionsToolService), typeof(Automation.AutomationToolService), typeof(Build.BuildToolService), typeof(Debugging.DebuggingToolService), typeof(Diagnostics.DiagnosticsToolService), typeof(Discovery.DiscoveryToolService), typeof(Editing.EditingToolService), typeof(Navigation.NavigationToolService), typeof(Projects.ProjectsToolService), typeof(Sessions.SessionsToolService), typeof(Testing.TestingToolService)];
    internal static IEnumerable<MethodInfo> ToolMethods => ToolTypes.SelectMany(type => type.GetMethods());

    private static readonly BrokerToolDescriptor[] ToolDescriptors = CreateToolDescriptors();

    internal static IReadOnlyList<BrokerToolDescriptor> DiscoveryDescriptors => ToolDescriptors;


    private static BrokerToolDescriptor[] CreateToolDescriptors()
    {
        return ToolMethods
            .Select(method => new
            {
                Method = method,
                Tool = method.GetCustomAttribute<McpServerToolAttribute>(),
                Description = method.GetCustomAttribute<DescriptionAttribute>(),
                BrokerMetadata = method.GetCustomAttribute<BrokerToolMetadataAttribute>()
            })
            .Where(entry => entry.Tool is not null)
            .Select(entry =>
            {
                var tool = entry.Tool!;
                var name = StringGuard.IsNullOrWhiteSpace(tool.Name)
                    ? ToMcpToolName(entry.Method.Name)
                    : tool.Name!;
                var description = entry.Description?.Description;
                var brokerMetadata = entry.BrokerMetadata ??
                    throw new InvalidOperationException($"Tool '{name}' is missing [BrokerToolMetadata].");

                return new BrokerToolDescriptor(
                    name,
                    StringGuard.IsNullOrWhiteSpace(description) ? name : description,
                    RequiresVisualStudioSession: brokerMetadata.RequiresVisualStudioSession,
                    Title: StringGuard.IsNullOrWhiteSpace(tool.Title) ? name : tool.Title,
                    ReadOnly: tool.ReadOnly,
                    Destructive: tool.Destructive,
                    Idempotent: tool.Idempotent,
                    OpenWorld: tool.OpenWorld,
                    UseStructuredContent: tool.UseStructuredContent,
                    IconSource: tool.IconSource,
                    Category: brokerMetadata.Category,
                    McpEndpointPath: McpEndpointRouting.ResolveEndpointPath(name));
            })
            .OrderBy(descriptor => descriptor.Name, StringComparer.Ordinal)
            .ToArray();
    }

    internal Actions.ActionsToolService Actions { get; }
    internal Automation.AutomationToolService Automation { get; }
    internal Build.BuildToolService Build { get; }
    internal Debugging.DebuggingToolService Debugging { get; }
    internal Diagnostics.DiagnosticsToolService Diagnostics { get; }
    internal Discovery.DiscoveryToolService Discovery { get; }
    internal Editing.EditingToolService Editing { get; }
    internal Navigation.NavigationToolService Navigation { get; }
    internal Projects.ProjectsToolService Projects { get; }
    internal Sessions.SessionsToolService Sessions { get; }
    internal Testing.TestingToolService Testing { get; }
    internal IReadOnlyList<object> ToolInstances => [Actions, Automation, Build, Debugging, Diagnostics, Discovery, Editing, Navigation, Projects, Sessions, Testing];

    public BrokerToolService(BrokerRuntime runtime, IInspectionResponseFormatter inspectionResponseFormatter)
        : base(runtime, inspectionResponseFormatter)
    {
        Actions = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Automation = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Build = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Debugging = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Diagnostics = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Discovery = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Editing = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Navigation = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Projects = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Sessions = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Testing = new(this, runtime, inspectionResponseFormatter, _dialogs);
    }

    internal BrokerToolService(BrokerRuntime runtime, IDialogAutomationService dialogs)
        : base(runtime, new InspectionResponseFormatter(), new DialogAutomationCoordinator(dialogs))
    {
        var inspectionResponseFormatter = _inspectionResponseFormatter;
        Actions = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Automation = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Build = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Debugging = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Diagnostics = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Discovery = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Editing = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Navigation = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Projects = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Sessions = new(this, runtime, inspectionResponseFormatter, _dialogs);
        Testing = new(this, runtime, inspectionResponseFormatter, _dialogs);
    }

    public Task<ToolResponse<CodeActionsApplyResult>> CodeActionsPreview(string documentPath, int line, int column,
        string actionId, int? endLine = null, int? endColumn = null,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null,
        CancellationToken cancellationToken = default) => Actions.CodeActionsPreview(documentPath, line, column, actionId, endLine, endColumn, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CodeActionsApplyResult>> CodeActionsRevert(string recoveryId,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null,
        CancellationToken cancellationToken = default) => Actions.CodeActionsRevert(recoveryId, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<EditPreviewResult>> EditPreview(

        string? operation = null,

        string? path = null,

        string? text = null,
        bool createIfMissing = false,
        bool saveAfterEdit = false,

        int line = 0,

        int column = 0,

        int startLine = 0,

        int startColumn = 0,

        int endLine = 0,

        int endColumn = 0,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Actions.EditPreview(operation, path, text, createIfMissing, saveAfterEdit, line, column, startLine, startColumn, endLine, endColumn, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<EditDecisionResult>> EditApprove(
        string? editId = null,
        bool saveAfterApply = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Actions.EditApprove(editId, saveAfterApply, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<EditDecisionResult>> EditReject(
        string? editId = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Actions.EditReject(editId, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<PendingEditListResult>> EditListPending(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Actions.EditListPending(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> ConsoleRead(string? target = null, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.ConsoleRead(target, timeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> ConsoleSend(string text, string? target = null, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.ConsoleSend(text, target, timeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> ConsoleGetInfo(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.ConsoleGetInfo(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiCaptureWindow(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiCaptureWindow(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiCaptureRegion(int x, int y, int width, int height, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiCaptureRegion(x, y, width, height, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiSnapshot(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiSnapshot(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiGetTree(string? target = null, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiGetTree(target, timeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiFindElements( string? selector = null, string? target = null, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiFindElements(selector, target, timeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiGetElement( string? selector = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiGetElement(selector, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiClick( string selector, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiClick(selector, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiDoubleClick( string selector, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiDoubleClick(selector, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiRightClick( string selector, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiRightClick(selector, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiDrag( string selector, int x, int y, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiDrag(selector, x, y, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiSetValue( string selector, string text, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiSetValue(selector, text, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiInvoke( string selector, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiInvoke(selector, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiSendKeys(string text, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiSendKeys(text, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiWaitForElement( string? selector = null, string? target = null, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiWaitForElement(selector, target, timeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> UiWaitIdle(string? target = null, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Automation.UiWaitIdle(target, timeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public ToolResponse<SessionAutomationControl> SessionAutomationControl(string sessionId, bool? paused = null) => Automation.SessionAutomationControl(sessionId, paused);

    public Task<ToolResponse<IReadOnlyList<DialogInfo>>> DialogList(
         string? sessionId = null,
         string? solutionName = null,
         string? solutionPath = null,
        CancellationToken cancellationToken = default) => Automation.DialogList(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<bool>> DialogRespond(
         string dialogId,
         string buttonId,
         string? sessionId = null,
         string? solutionName = null,
         string? solutionPath = null,
        CancellationToken cancellationToken = default) => Automation.DialogRespond(dialogId, buttonId, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<IReadOnlyList<WindowListEntry>>> WindowList(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        bool includeObjectKind = false) => Automation.WindowList(sessionId, solutionName, solutionPath, cancellationToken, includeObjectKind);

    public Task<ToolResponse<WindowActivateResult>> WindowActivate(
        string? caption = null,
        string? objectKind = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Automation.WindowActivate(caption, objectKind, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ToolWindowResult>> ToolwindowShow(

        string? caption = null,

        string? objectKind = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Automation.ToolwindowShow(caption, objectKind, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ToolWindowResult>> ToolwindowHide(

        string? caption = null,

        string? objectKind = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Automation.ToolwindowHide(caption, objectKind, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildSolutionResult>> BuildSolution(
        bool waitForBuildToFinish = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Build.BuildSolution(waitForBuildToFinish, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildStatusInfo>> BuildStatus(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Build.BuildStatus(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildAndGetErrorsResult>> BuildAndGetErrors(
        bool includeWarnings = true,
        int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Build.BuildAndGetErrors(includeWarnings, maxItems, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<OutputReadResult>> OutputRead(
        string? paneName = null,
        int maxChars = 8000,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Build.OutputRead(paneName, maxChars, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildSolutionResult>> BuildProject(string projectName, bool waitForBuildToFinish = true, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.BuildProject(projectName, waitForBuildToFinish, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildStatusInfo>> BuildCancel(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.BuildCancel(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildSolutionResult>> CleanSolution(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.CleanSolution(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildSolutionResult>> RebuildSolution(bool waitForBuildToFinish = true, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.RebuildSolution(waitForBuildToFinish, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildConfigurationInfo>> BuildConfigurationGet(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.BuildConfigurationGet(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BuildConfigurationInfo>> BuildConfigurationSet(
         string configuration,
         string? platform = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.BuildConfigurationSet(configuration, platform, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<OutputPaneListResult>> OutputListPanes(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.OutputListPanes(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<OutputReadResult>> OutputWrite(string text, string? paneName = null, bool activate = false, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.OutputWrite(text, paneName, activate, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<OutputReadResult>> OutputClear(string? paneName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.OutputClear(paneName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CoverageResultPage>> TestCoverageRun(string projectName, string? filter = null,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.TestCoverageRun(projectName, filter, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CoverageResultPage>> TestCoverageResults(string runId, int offset = 0, int maxFiles = 10,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.TestCoverageResults(runId, offset, maxFiles, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CoverageLinePage>> TestCoverageFile(string runId, string path, int offset = 0, int maxLines = 100,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Build.TestCoverageFile(runId, path, offset, maxLines, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TaskListResult>> TaskListGet(
        bool includeCommentTasks = true,
        bool includeUserTasks = true,
        int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Build.TaskListGet(includeCommentTasks, includeUserTasks, maxItems, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TaskListMutationResult>> TaskListAdd(

        string description,

        string priority = "Medium",
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Build.TaskListAdd(description, priority, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TaskListMutationResult>> TaskListRemove(

        int index,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Build.TaskListRemove(index, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TaskListMutationResult>> TaskListSetChecked(

        int index,
        bool @checked,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Build.TaskListSetChecked(index, @checked, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BreakpointDiagnosticsOutput>> BreakpointDiagnostics(int offset = 0, int maxItems = 50,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.BreakpointDiagnostics(offset, maxItems, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebuggerStateInfo>> DebugStatus(
         string? sessionId = null,
         string? solutionName = null,
         string? solutionPath = null,
         string? operationId = null,
        CancellationToken cancellationToken = default) => Debugging.DebugStatus(sessionId, solutionName, solutionPath, operationId, cancellationToken);

    public Task<ToolResponse<HotReloadApplyResult>> DebugHotReloadApply(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.DebugHotReloadApply(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebuggerStateInfo>> DebugGetMode(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.DebugGetMode(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebuggerStateInfo>> DebugStart(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.DebugStart(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebuggerStateInfo>> DebugStop(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.DebugStop(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebuggerStateInfo>> DebugContinue(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        int timeoutSeconds = global::NetVsMcp.Broker.Core.ToolServices.Debugging.DebuggingToolService.DefaultContinueTimeoutSeconds) =>
        Debugging.DebugContinue(sessionId, solutionName, solutionPath, cancellationToken, timeoutSeconds);

    public Task<ToolResponse<DebuggerStateInfo>> DebugBreak(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.DebugBreak(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebuggerStateInfo>> DebugStep(
        DebugStepKind stepKind = DebugStepKind.Over,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.DebugStep(stepKind, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BreakpointInfo>> BreakpointSet(

        string documentPath,

        int line,

        int column = 1,

        string? condition = null,

        string? action = null,

        string? actionMessage = null,

        bool continueAfterAction = false,

        int? hitCount = null,

        string? hitCountType = null,

        string? dependsOnBreakpointName = null,

        string? groupName = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.BreakpointSet(documentPath, line, column, condition, action, actionMessage, continueAfterAction, hitCount, hitCountType, dependsOnBreakpointName, groupName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BreakpointListResult>> BreakpointList(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.BreakpointList(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BreakpointInfo>> TracepointSet(
        string documentPath, int line, string message, string? filePath = null, string? groupName = null,
        string? condition = null, int column = 1, int? hitCount = null, string? hitCountType = null,
        string? session = null, CancellationToken cancellationToken = default) =>
        Debugging.TracepointSet(documentPath, line, message, filePath, groupName, condition, column,
            hitCount, hitCountType, session, cancellationToken);

    public Task<ToolResponse<TracepointRemoveResult>> TracepointRemove(
        string? name = null, string? groupName = null, string? filePath = null,
        string? session = null, CancellationToken cancellationToken = default) =>
        Debugging.TracepointRemove(name, groupName, filePath, session, cancellationToken);

    public Task<ToolResponse<TracepointResultsResult>> TracepointResults(
         string? name = null,
         long afterSequence = 0,
         int maxRecords = 100,
        string? session = null,
        CancellationToken cancellationToken = default,
         string? groupName = null,
         string? documentPath = null,
         int? line = null) => Debugging.TracepointResults(name, afterSequence, maxRecords, session, cancellationToken, groupName, documentPath, line);

    public Task<ToolResponse<TracepointResultsClearResult>> TracepointResultsClear(
         string? name = null,
         bool all = false,
        string? session = null,
        CancellationToken cancellationToken = default,
         string? groupName = null,
         string? documentPath = null,
         int? line = null) => Debugging.TracepointResultsClear(name, all, session, cancellationToken, groupName, documentPath, line);

    public Task<ToolResponse<BreakpointGroupListResult>> BreakpointGroupList(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        string? groupName = null) => Debugging.BreakpointGroupList(sessionId, solutionName, solutionPath, cancellationToken, groupName);

    public Task<ToolResponse<BreakpointRemoveResult>> BreakpointRemove(
        string? name = null,

        string? documentPath = null,

        int line = 0,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.BreakpointRemove(name, documentPath, line, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BreakpointEnableResult>> BreakpointEnable(
        bool enabled,
        string? name = null,

        string? documentPath = null,

        int line = 0,

        bool continueExecution = false,
        int settleTimeoutMilliseconds = 300,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.BreakpointEnable(enabled, name, documentPath, line, continueExecution, settleTimeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BreakpointGroupOperationResult>> BreakpointGroupEnable(
        string groupName,
        bool enabled,

        bool continueExecution = false,
        int settleTimeoutMilliseconds = 300,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.BreakpointGroupEnable(groupName, enabled, continueExecution, settleTimeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<BreakpointGroupOperationResult>> BreakpointGroupRemove(
        string groupName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.BreakpointGroupRemove(groupName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CallStackResult>> DebugGetCallstack(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,

        int maxFrames = global::NetVsMcp.Broker.Core.ToolServices.Debugging.DebuggingToolService.DefaultCallStackFrameLimit,
        CancellationToken cancellationToken = default,
        string? expectedStopId = null, long? expectedGeneration = null, int? threadId = null) => Debugging.DebugGetCallstack(sessionId, solutionName, solutionPath, maxFrames, cancellationToken, expectedStopId, expectedGeneration, threadId);

    public Task<ToolResponse<DebugSelectFrameResult>> DebugSelectFrame(
         int frameIndex,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.DebugSelectFrame(frameIndex, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<LocalsResult>> DebugGetLocals(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,

        int? stackFrame = null,

        int? threadId = null,
        CancellationToken cancellationToken = default,

        string? expectedStopId = null,

        long? expectedGeneration = null) => Debugging.DebugGetLocals(sessionId, solutionName, solutionPath, stackFrame, threadId, cancellationToken, expectedStopId, expectedGeneration);

    public Task<ToolResponse<EvaluateExpressionResult>> DebugEvaluate(
        string expression,
        int timeoutMilliseconds = 5000,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,

        int? stackFrame = null,

        int? threadId = null,
        CancellationToken cancellationToken = default,

        string? expectedStopId = null,

        long? expectedGeneration = null, bool includeContext = false) => Debugging.DebugEvaluate(expression, timeoutMilliseconds, sessionId, solutionName, solutionPath, stackFrame, threadId, cancellationToken, expectedStopId, expectedGeneration, includeContext);

    public Task<ToolResponse<DebugSnapshotResult>> DebugSnapshot(

        DebugAdvanceAction? action = null,

        string[]? include = null,

        int settleTimeoutMilliseconds = 300,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,

        string[]? watchExpressions = null,

        int maxFrames = global::NetVsMcp.Broker.Core.ToolServices.Debugging.DebuggingToolService.DefaultCallStackFrameLimit,

        int? stackFrame = null,

        int? threadId = null,

        ModuleListRequest? moduleOptions = null,
        CancellationToken cancellationToken = default,

        string? expectedStopId = null,

        long? expectedGeneration = null,
         bool includeContext = false) => Debugging.DebugSnapshot(action, include, settleTimeoutMilliseconds, sessionId, solutionName, solutionPath, watchExpressions, maxFrames, stackFrame, threadId, moduleOptions, cancellationToken, expectedStopId, expectedGeneration, includeContext);

    public Task<ToolResponse<DebugSnapshotResult>> DebugWaitForBreak(

        int timeoutSeconds = 30,

        string[]? include = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,

        string[]? watchExpressions = null,

        int maxFrames = global::NetVsMcp.Broker.Core.ToolServices.Debugging.DebuggingToolService.DefaultCallStackFrameLimit,

        int? stackFrame = null,

        int? threadId = null,

        ModuleListRequest? moduleOptions = null,
        CancellationToken cancellationToken = default,

        string? expectedStopId = null,

        long? expectedGeneration = null,
         bool includeContext = false) => Debugging.DebugWaitForBreak(timeoutSeconds, include, sessionId, solutionName, solutionPath, watchExpressions, maxFrames, stackFrame, threadId, moduleOptions, cancellationToken, expectedStopId, expectedGeneration, includeContext);

    public Task<ToolResponse<DebugEvalManyResult>> DebugEvalMany(

        string[] expressions,
        int timeoutMilliseconds = 5000,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,

        int? stackFrame = null,

        int? threadId = null,
        CancellationToken cancellationToken = default,

        string? expectedStopId = null,

        long? expectedGeneration = null) => Debugging.DebugEvalMany(expressions, timeoutMilliseconds, sessionId, solutionName, solutionPath, stackFrame, threadId, cancellationToken, expectedStopId, expectedGeneration);

    public Task<ToolResponse<DebuggerStateInfo>> DebugStartWithoutDebugging(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.DebugStartWithoutDebugging(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebuggerStateInfo>> DebugRestart(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.DebugRestart(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebugAttachResult>> DebugAttach(
        int? processId = null,
        string? processName = null,
        string? transport = null,
        string? transportQualifier = null,
        string? engine = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.DebugAttach(processId, processName, transport, transportQualifier, engine, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebugThreadListResult>> DebugGetThreads(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.DebugGetThreads(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebugSetVariableResult>> DebugSetVariable(string name, string value, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, int? stackFrame = null, int? threadId = null, CancellationToken cancellationToken = default) => Debugging.DebugSetVariable(name, value, timeoutMilliseconds, sessionId, solutionName, solutionPath, stackFrame, threadId, cancellationToken);

    public Task<ToolResponse<WatchOperationResult>> WatchAdd(string expression, string? sessionId = null, string? solutionName = null, string? solutionPath = null, int? stackFrame = null, int? threadId = null, CancellationToken cancellationToken = default,
        string? expectedStopId = null, long? expectedGeneration = null, bool includeContext = false) => Debugging.WatchAdd(expression, sessionId, solutionName, solutionPath, stackFrame, threadId, cancellationToken, expectedStopId, expectedGeneration, includeContext);

    public Task<ToolResponse<WatchOperationResult>> WatchRemove(

        string expression,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.WatchRemove(expression, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<WatchListResult>> WatchList(string? sessionId = null, string? solutionName = null, string? solutionPath = null, int? stackFrame = null, int? threadId = null, CancellationToken cancellationToken = default,
        string? expectedStopId = null, long? expectedGeneration = null, bool includeContext = false) => Debugging.WatchList(sessionId, solutionName, solutionPath, stackFrame, threadId, cancellationToken, expectedStopId, expectedGeneration, includeContext);

    public Task<ToolResponse<ThreadSwitchResult>> ThreadSwitch(int threadId, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ThreadSwitch(threadId, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ThreadSetFrozenResult>> ThreadSetFrozen(int threadId, bool frozen, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ThreadSetFrozen(threadId, frozen, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ThreadCallStackResult>> ThreadGetCallstack(int threadId, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ThreadGetCallstack(threadId, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<IReadOnlyList<ProcessListEntry>>> ProcessListDebugged(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ProcessListDebugged(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<IReadOnlyList<ProcessListEntry>>> ProcessListLocal(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ProcessListLocal(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProcessDetachResult>> ProcessDetach(int? processId = null, string? processName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ProcessDetach(processId, processName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProcessTerminateResult>> ProcessTerminate(int? processId = null, string? processName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ProcessTerminate(processId, processName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ImmediateExecuteResult>> ImmediateExecute(

        string? statement = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        int? stackFrame = null,

        int? threadId = null,
        CancellationToken cancellationToken = default) => Debugging.ImmediateExecute(statement, sessionId, solutionName, solutionPath, stackFrame, threadId, cancellationToken);

    public Task<ToolResponse<ExceptionSettingsResult>> ExceptionSettingsGet(string? exceptionName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ExceptionSettingsGet(exceptionName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ExceptionSettingsResult>> ExceptionSettingsSet(
        string exceptionName,

        bool breakOnThrown,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Debugging.ExceptionSettingsSet(exceptionName, breakOnThrown, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ParallelStacksResult>> ParallelStacks(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ParallelStacks(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ParallelWatchResult>> ParallelWatch(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.ParallelWatch(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TestDebugResult>> TestDebug(

        string? projectName = null,

        string? filter = null,

        int attachTimeoutSeconds = 30,

        bool noBuild = false,

        string? configuration = null,

        string? framework = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
         string? backend = null) => Debugging.TestDebug(projectName, filter, attachTimeoutSeconds, noBuild, configuration, framework, sessionId, solutionName, solutionPath, cancellationToken, backend);

    public Task<ToolResponse<DebugExceptionResult>> DebugException(string expectedStopId, long expectedGeneration,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.DebugException(expectedStopId, expectedGeneration, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DebugFrameInspectionResult>> DebugExpand(
         string expression,
         string expectedStopId,
         long expectedGeneration,
         int[]? memberPath = null,
         int childOffset = 0,
         int maxChildren = 20,
         int maxDepth = 1,
         int maxNodes = 100,
         int maxValueCharacters = 1024,
         int budgetMilliseconds = 1000,
         bool allowFunctionEvaluation = false,
         int stackFrame = 0,
         int? threadId = null,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null,
        CancellationToken cancellationToken = default,  bool includeContext = false) => Debugging.DebugExpand(expression, expectedStopId, expectedGeneration, memberPath, childOffset, maxChildren, maxDepth, maxNodes, maxValueCharacters, budgetMilliseconds, allowFunctionEvaluation, stackFrame, threadId, sessionId, solutionName, solutionPath, cancellationToken, includeContext);

    public Task<ToolResponse<DebugRunToResult>> DebugRunTo(string documentPath, int line, string expectedStopId,
        long expectedGeneration, int expectedProcessId, int column = 1, int timeoutSeconds = 30,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.DebugRunTo(documentPath, line, expectedStopId, expectedGeneration, expectedProcessId, column, timeoutSeconds, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ModuleListResult>> ModuleList(
         int? processId = null,
         string? name = null,
        bool includeSymbolLoadInformation = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default, int offset = 0, int maxItems = 100) => Debugging.ModuleList(processId, name, includeSymbolLoadInformation, sessionId, solutionName, solutionPath, cancellationToken, offset, maxItems);

    public Task<ToolResponse<DebugSourceEvidenceResult>> DebugSourceEvidence(string expectedStopId, long expectedGeneration,
        int expectedProcessId, int? threadId = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null,
        CancellationToken cancellationToken = default, bool includeChecksums = false) => Debugging.DebugSourceEvidence(expectedStopId, expectedGeneration, expectedProcessId, threadId, sessionId, solutionName, solutionPath, cancellationToken, includeChecksums);

    public Task<ToolResponse<AutomationResult>> WebConnect(string? url = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebConnect(url, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebDisconnect(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebDisconnect(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebStatus(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebStatus(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebNavigate(string? url = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebNavigate(url, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebScreenshot(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebScreenshot(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebDomGet(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebDomGet(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebDomQuery(string selector, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebDomQuery(selector, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebConsole(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebConsole(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebJsExecute(string? text = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebJsExecute(text, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebBlazorInspect(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebBlazorInspect(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebBlazorWaitReady(int timeoutMilliseconds = 10000, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebBlazorWaitReady(timeoutMilliseconds, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebBlazorGetComponents(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebBlazorGetComponents(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebBlazorGetState(string? selector = null, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebBlazorGetState(selector, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebBlazorTriggerEvent(string selector, string eventName, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebBlazorTriggerEvent(selector, eventName, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebBlazorInspectCircuit(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebBlazorInspectCircuit(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebBlazorInspectWasm(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebBlazorInspectWasm(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebNetwork(string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebNetwork(target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebElementClick(string selector, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebElementClick(selector, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> WebElementSetValue(string selector, string text, string? target = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Debugging.WebElementSetValue(selector, text, target, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ErrorListResult>> ErrorsList(
        bool includeWarnings = true,
        int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Diagnostics.ErrorsList(includeWarnings, maxItems, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DiagnosticsForDocumentResult>> DiagnosticsForDocument(

        string? documentPath = null,
        bool includeWarnings = true,
        int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Diagnostics.DiagnosticsForDocument(documentPath, includeWarnings, maxItems, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<AutomationResult>> DiagnosticsBindingErrors(string? target = null, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Diagnostics.DiagnosticsBindingErrors(target, timeoutMilliseconds, sessionId, solutionName, solutionPath, cancellationToken);

    public ToolResponse<BrokerLogResult> VsGetLogs(int maxFiles = 5, int maxCharsPerFile = 8000, string? minLevel = null) => Diagnostics.VsGetLogs(maxFiles, maxCharsPerFile, minLevel);

    internal Task<ToolResponse<SessionCapabilityReport>> SessionCapabilities(string? sessionId = null,
        string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Discovery.SessionCapabilities(sessionId, solutionName, solutionPath, cancellationToken);

    internal string? GetResponseSolutionPath(IEnumerable<KeyValuePair<string, JsonElement>>? arguments) => Discovery.GetResponseSolutionPath(arguments);

    public Task<ToolResponse<DocumentDiagnosticsResult>> DocumentDiagnostics(
         string path,
         string? expectedTextVersion = null,
         string? projectName = null,
         bool includeWarnings = true,
         int offset = 0,
         int maxItems = 100,
        string? sessionId = null, string? solutionName = null,
        string? solutionPath = null, CancellationToken cancellationToken = default) => Editing.DocumentDiagnostics(path, expectedTextVersion, projectName, includeWarnings, offset, maxItems, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<string?>> DocumentActive(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.DocumentActive(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentOutlineResult>> DocumentOutline(

        string documentPath,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.DocumentOutline(documentPath, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentReadOutput>> DocumentRead(

        string? path = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,

        int startLine = 1,

        int? lineCount = null,
        CancellationToken cancellationToken = default,

        int startColumn = 1) => Editing.DocumentRead(path, sessionId, solutionName, solutionPath, startLine, lineCount, cancellationToken, startColumn);

    public Task<ToolResponse<EditorDocumentInfo>> DocumentOpen(

        string? path = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.DocumentOpen(path, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<OpenRelevantFilesResult>> OpenRelevantFiles(

        string[]? paths = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.OpenRelevantFiles(paths, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentListResult>> DocumentList(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Editing.DocumentList(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentCloseResult>> DocumentClose(

        string path = "",
        DocumentClosePolicy policy = DocumentClosePolicy.NoSave,
        bool allowDirtyDiscard = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.DocumentClose(path, policy, allowDirtyDiscard, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<SelectionInfo?>> SelectionGet(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.SelectionGet(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentMutationResult>> DocumentWrite(

        string? path = null,

        string? text = null,
        bool createIfMissing = false,
        bool saveAfterWrite = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.DocumentWrite(path, text, createIfMissing, saveAfterWrite, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentMutationResult>> DocumentSave(

        string? path = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.DocumentSave(path, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentMutationResult>> EditorInsert(

        string? path = null,

        int? line = null,

        int? column = null,

        string? text = null,
        bool saveAfterEdit = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.EditorInsert(path, line, column, text, saveAfterEdit, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentMutationResult>> EditorReplace(

        string? path = null,

        int? startLine = null,

        int? startColumn = null,

        int? endLine = null,

        int? endColumn = null,

        string? text = null,
        bool saveAfterEdit = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.EditorReplace(path, startLine, startColumn, endLine, endColumn, text, saveAfterEdit, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<EditorDocumentInfo>> EditorGotoLine(

        string? path = null,

        int? line = null,

        int? column = 1,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.EditorGotoLine(path, line, column, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<SelectionInfo>> SelectionSet(

        string? path = null,

        int? startLine = null,

        int? startColumn = null,

        int? endLine = null,

        int? endColumn = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.SelectionSet(path, startLine, startColumn, endLine, endColumn, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<DocumentCleanupResult>> DocumentCleanup(

        string? path = null,
        bool saveAfterCleanup = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.DocumentCleanup(path, saveAfterCleanup, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<FormatAndOrganizeResult>> FormatAndOrganize(

        string? path = null,
        bool saveAfterCleanup = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.FormatAndOrganize(path, saveAfterCleanup, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<RenameSymbolPreviewResult>> RenameSymbolPreview(

        string documentPath,

        int line,

        int column,
        string newName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.RenameSymbolPreview(documentPath, line, column, newName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<RenameSymbolApplyResult>> RenameSymbolApply(

        string documentPath,

        int line,

        int column,
        string newName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.RenameSymbolApply(documentPath, line, column, newName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CodeActionsListResult>> CodeActionsList(

        string documentPath,

        int line,

        int column,

        int? endLine = null,

        int? endColumn = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Editing.CodeActionsList(documentPath, line, column, endLine, endColumn, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CodeActionsApplyResult>> CodeActionsApply(

        string documentPath,

        int line,

        int column,

        int? index = null,

        int? endLine = null,

        int? endColumn = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        string? actionId = null) => Editing.CodeActionsApply(documentPath, line, column, index, endLine, endColumn, sessionId, solutionName, solutionPath, cancellationToken, actionId);

    public Task<ToolResponse<IReadOnlyCollection<string>>> CodeDocumentSymbols(

        string documentPath,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.CodeDocumentSymbols(documentPath, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<GoToDefinitionResult>> CodeGoToDefinition(

        string documentPath,

        int line,

        int column,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.CodeGoToDefinition(documentPath, line, column, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<FindReferencesResult>> CodeFindReferences(

        string documentPath,

        int line,

        int column,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.CodeFindReferences(documentPath, line, column, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<SymbolContextResult>> SymbolContext(

        string documentPath,

        int line,

        int column,
        int contextLines = 4,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.SymbolContext(documentPath, line, column, contextLines, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<FindImplementationsResult>> FindImplementations(

        string documentPath,

        int line,

        int column,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.FindImplementations(documentPath, line, column, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CallHierarchyResult>> CallHierarchyGet(

        string documentPath,

        int line,

        int column,

        string direction = "incoming",

        int maxDepth = 3,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.CallHierarchyGet(documentPath, line, column, direction, maxDepth, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TextSearchResult>> EditorFind(
        string query,

        string path = "",
        bool matchCase = false,
        bool wholeWord = false,
        bool useRegex = false,
        int maxResults = 50,
        int contextLines = 0,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.EditorFind(query, path, matchCase, wholeWord, useRegex, maxResults, contextLines, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TextSearchResult>> FindInFiles(
        string query,

        string? rootPath = null,
        string? filePattern = null,
        bool matchCase = false,
        bool wholeWord = false,
        bool useRegex = false,
        int maxResults = 50,
        int contextLines = 0,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.FindInFiles(query, rootPath, filePattern, matchCase, wholeWord, useRegex, maxResults, contextLines, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<FindImplementationsResult>> CodeGoToImplementation(

        string documentPath,
        int line,
        int column,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Navigation.CodeGoToImplementation(documentPath, line, column, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<CodeWorkspaceSymbolsResult>> CodeWorkspaceSymbols(string query, int maxResults = 50, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Navigation.CodeWorkspaceSymbols(query, maxResults, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<GitContextResult>> GitContext(
        string? rootPath = null,
        int maxFiles = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.GitContext(rootPath, maxFiles, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<PackageRestoreResult>> PackageRestore(
        string? projectName = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.PackageRestore(projectName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectReferenceResult>> ProjectAddReference(
        string projectName,
        string reference,
        string referenceType = "assembly",
        string? hintPath = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.ProjectAddReference(projectName, reference, referenceType, hintPath, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectReferenceResult>> ProjectRemoveReference(
        string projectName,
        string reference,
        string referenceType = "assembly",
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.ProjectRemoveReference(projectName, reference, referenceType, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<NugetListResult>> NugetList(string? projectName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Projects.NugetList(projectName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<NugetSearchResult>> NugetSearch(string query, int maxResults = 20, bool includePrerelease = false, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Projects.NugetSearch(query, maxResults, includePrerelease, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<NugetMutationResult>> NugetInstall(string projectName, string packageId, string? version = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Projects.NugetInstall(projectName, packageId, version, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<NugetMutationResult>> NugetUpdate(string projectName, string packageId, string? version = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Projects.NugetUpdate(projectName, packageId, version, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<NugetMutationResult>> NugetUninstall(string projectName, string packageId, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Projects.NugetUninstall(projectName, packageId, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<SolutionInfoResult>> SolutionInfo(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.SolutionInfo(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<SolutionInfoResult>> SolutionOpen(
        string path,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.SolutionOpen(path, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<SolutionInfoResult>> SolutionClose(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.SolutionClose(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectListResult>> ProjectList(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.ProjectList(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectInfo>> SolutionAddProject(
        string projectPath,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.SolutionAddProject(projectPath, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectInfo>> SolutionRemoveProject(
        string projectName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.SolutionRemoveProject(projectName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectInfo?>> ProjectInfo(
        string projectName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.ProjectInfo(projectName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectInfo>> ProjectAddFile(
        string projectName,
        string filePath,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.ProjectAddFile(projectName, filePath, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<StartupProjectResult>> StartupProjectGet(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.StartupProjectGet(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<SolutionOverviewResult>> SolutionOverview(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.SolutionOverview(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectDependenciesResult>> ProjectDependencies(
        string projectName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.ProjectDependencies(projectName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<StartupProjectResult>> StartupProjectSet(
        string projectName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Projects.StartupProjectSet(projectName, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ProjectFileResult>> ProjectRemoveFile(string projectName, string filePath, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Projects.ProjectRemoveFile(projectName, filePath, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<VsEventBatch>> VsEvents(
         string? epoch = null,
         long? afterSequence = null,
         int timeoutSeconds = 0,
         int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) => Sessions.VsEvents(epoch, afterSequence, timeoutSeconds, maxItems, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<VsCloseInstanceResult>> VsCloseInstance(string? ownershipToken = null, int timeoutSeconds = 10,
        CancellationToken cancellationToken = default, string? sessionId = null) => Sessions.VsCloseInstance(ownershipToken, timeoutSeconds, cancellationToken, sessionId);

    public ToolResponse<IReadOnlyCollection<VsSessionInfo>> VsListSessions() => Sessions.VsListSessions();

    public ToolResponse<BrokerStatus> VsGetStatus() => Sessions.VsGetStatus();

    public ToolResponse<BrokerDoctorResult> NetVsDoctor(string? sessionId = null) => Sessions.NetVsDoctor(sessionId);

    public ToolResponse<BrokerCapabilities> GetHelp(bool? requiresVisualStudioSession = null, string? profile = null, string? query = null, bool compact = false) => Sessions.GetHelp(requiresVisualStudioSession, profile, query, compact);

    public ToolResponse<BestPracticeGuideToolResult> NetVsGetBestPractices(
        string? guide = null,
        string? file = null) => Sessions.NetVsGetBestPractices(guide, file);

    public ToolResponse<ToolUsageSummaryResult> VsGetUsageSummary(
        string? fromDate = null,
        string? toDate = null,
        string groupBy = "day",
        string? toolName = null,
        string? category = null,
        string? appVersion = null,
        bool includeFailures = true) => Sessions.VsGetUsageSummary(fromDate, toDate, groupBy, toolName, category, appVersion, includeFailures);

    public ToolResponse<VsSessionStatus> VsGetSession(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null) => Sessions.VsGetSession(sessionId, solutionName, solutionPath);

    public ToolResponse<VsSessionInfo> VsSelectSession(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null) => Sessions.VsSelectSession(sessionId, solutionName, solutionPath);

    public ToolResponse<BrokerPing> VsPing(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null) => Sessions.VsPing(sessionId, solutionName, solutionPath);

    public Task<ToolResponse<VsLaunchInstanceResult>> VsLaunchInstance(
        string? solutionPath = null,
        bool experimental = false,
        string? edition = null,
        int timeoutSeconds = 60,
        CancellationToken cancellationToken = default) => Sessions.VsLaunchInstance(solutionPath, experimental, edition, timeoutSeconds, cancellationToken);

    public Task<ToolResponse<VsContextSnapshotResult>> VsContextSnapshot(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Sessions.VsContextSnapshot(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<ExecuteCommandResult>> ExecuteCommand(
        string commandName,
        string? arguments = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Sessions.ExecuteCommand(commandName, arguments, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<VsSessionInfo>> GetStatus(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Sessions.GetStatus(sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TestOperationResult>> TestDiscover(

        string? projectName = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
         string? backend = null) => Testing.TestDiscover(projectName, sessionId, solutionName, solutionPath, cancellationToken, backend);

    public Task<ToolResponse<TestOperationResult>> TestRun(

        string? projectName = null,

        string? filter = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
         string? backend = null) => Testing.TestRun(projectName, filter, sessionId, solutionName, solutionPath, cancellationToken, backend);

    internal Task<ToolResponse<TestOperationResult>> TestResults(
        string? runId = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default) => Testing.TestResults(runId, sessionId, solutionName, solutionPath, cancellationToken);

    public Task<ToolResponse<TestRunAndGetResultsResult>> TestRunAndGetResults(

        string? projectName = null,

        string? filter = null,

        string? runId = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
         string? backend = null) => Testing.TestRunAndGetResults(projectName, filter, runId, sessionId, solutionName, solutionPath, cancellationToken, backend);

    public Task<ToolResponse<TestResultPageOutput>> TestResultsPage(
         string runId,
         int offset = 0,
         int maxItems = 25,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null,
        CancellationToken cancellationToken = default) => Testing.TestResultsPage(runId, offset, maxItems, sessionId, solutionName, solutionPath, cancellationToken);

}
