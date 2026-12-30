using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Build;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Build;

[McpServerToolType]
internal sealed partial class BuildToolService : BrokerToolServiceBase
{
    private readonly BrokerToolService _tools;
    internal BuildToolService(BrokerToolService tools, BrokerRuntime runtime, IInspectionResponseFormatter formatter, DialogAutomationCoordinator dialogs)
        : base(runtime, formatter, dialogs) => _tools = tools;
    [BrokerToolMetadata(BrokerToolCategory.Build, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "build_solution", Title = "Build Solution", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Starts a solution build in the routed VS session. When waitForBuildToFinish is false, use build_status, errors_list, or output tools to check progress and results. Returns buildId/outcome; compilation failure is a build outcome, not an MCP error.")]
    public async Task<ToolResponse<BuildSolutionResult>> BuildSolution(
        bool waitForBuildToFinish = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var target = CreateTarget(sessionId, solutionName, solutionPath);
        var request = new BuildSolutionRequest
        {
            WaitForBuildToFinish = waitForBuildToFinish
        };

        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            target,
            (connection, ct) => connection.BuildSolutionAsync(request, ct),
            cancellationToken);

        var response = ToValueToolResponse(dispatch);
        AuditToolResult(nameof(BuildSolution), target, response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "build_status", Title = "Build Status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns buildId/state/outcome/error count, including pending cancellation. Status may be unavailable before the session's first build; initialize with build_solution or build_and_get_errors.")]
    public async Task<ToolResponse<BuildStatusInfo>> BuildStatus(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            CreateTarget(sessionId, solutionName, solutionPath),
            static (connection, ct) => connection.BuildStatusAsync(ct),
            cancellationToken);

        var response = ToValueToolResponse(dispatch);
        AuditToolResult(nameof(BuildStatus), CreateTarget(sessionId, solutionName, solutionPath), response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }

    [BrokerToolMetadata(BrokerToolCategory.Build, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "build_and_get_errors", Title = "Build And Get Errors", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Builds the routed solution's active configuration and waits. Clears the Build pane when available; returns build status and bounded diagnostics from this build's output. Check build.outcome/build.lastBuildInfo. Returns errors before optional warnings; truncated marks omissions and diagnosticsUnavailable explains unreadable/unattributable output.")]
    public Task<ToolResponse<BuildAndGetErrorsResult>> BuildAndGetErrors(
        bool includeWarnings = true,
        int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (maxItems < 1)
        {
            return Task.FromResult(ToolResponse<BuildAndGetErrorsResult>.Fail("Max items must be greater than zero."));
        }

        var errorsRequest = new ErrorListRequest
        {
            IncludeWarnings = includeWarnings,
            MaxItems = maxItems
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var build = await connection.BuildSolutionAsync(new BuildSolutionRequest
                {
                    WaitForBuildToFinish = true,
                    CaptureDiagnostics = errorsRequest
                }, ct);
                var diagnostics = build.Diagnostics;
                return new BuildAndGetErrorsResult(build with { Diagnostics = null },
                    new ErrorListResult(diagnostics?.Items ?? [], "buildOutput"),
                    diagnostics?.Truncated ?? false,
                    diagnostics is null ? "The Visual Studio extension did not return build-scoped diagnostics." : diagnostics.Unavailable);
            },
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "output_read", Title = "Output Read", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Reads an output pane. Panes may appear only after creation or build/debug output; call output_list_panes first, or build before reading a cold Build pane. Returns text, truncated when true, and paneName only if not explicitly requested.")]
    public async Task<ToolResponse<OutputReadResult>> OutputRead(
        string? paneName = null,
        int maxChars = 8000,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (maxChars < 1)
        {
            return ToolResponse<OutputReadResult>.Fail("Max chars must be greater than zero.");
        }

        var request = new OutputReadRequest
        {
            PaneName = NormalizeOptional(paneName),
            MaxChars = maxChars
        };

        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            CreateTarget(sessionId, solutionName, solutionPath),
            (connection, ct) => connection.OutputReadAsync(request, ct),
            cancellationToken);

        var response = ToValueToolResponse(dispatch);
        AuditToolResult(nameof(OutputRead), CreateTarget(sessionId, solutionName, solutionPath), response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }

    [BrokerToolMetadata(BrokerToolCategory.Build, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "build_project", Title = "Build Project", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Builds one project in the routed VS session. Returns buildId/outcome; compilation failure is a build outcome, not an MCP error.")]
    public Task<ToolResponse<BuildSolutionResult>> BuildProject(string projectName, bool waitForBuildToFinish = true, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(projectName))
        {
            return Task.FromResult(FailWithCode<BuildSolutionResult>("Project name is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new BuildProjectRequest { ProjectName = projectName, WaitForBuildToFinish = waitForBuildToFinish };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.BuildProjectAsync(request, ct), cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Build, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "build_cancel", Title = "Build Cancel", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Cancels an active Visual Studio build. When no build is active, returns the current build status without issuing a cancellation command. Returns buildId/state/outcome/error count, including pending cancellation; a canceled build ends with outcome canceled.")]
    public Task<ToolResponse<BuildStatusInfo>> BuildCancel(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath, static (connection, ct) => connection.BuildCancelAsync(ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Build, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "clean_solution", Title = "Clean Solution", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Cleans the routed Visual Studio solution. Returns buildId/outcome; compilation failure is a build outcome, not an MCP error.")]
    public Task<ToolResponse<BuildSolutionResult>> CleanSolution(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(sessionId, solutionName, solutionPath, static (connection, ct) => connection.CleanSolutionAsync(ct), cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Build, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "rebuild_solution", Title = "Rebuild Solution", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Rebuilds the routed Visual Studio solution. Returns buildId/outcome; compilation failure is a build outcome, not an MCP error.")]
    public Task<ToolResponse<BuildSolutionResult>> RebuildSolution(bool waitForBuildToFinish = true, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        var request = new BuildSolutionRequest { WaitForBuildToFinish = waitForBuildToFinish };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.RebuildSolutionAsync(request, ct), cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "build_configuration_get", Title = "Build Configuration Get", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the active solution build configuration and platform. Returns direct data with explicit pagination, truncation, unavailable evidence and distinct identities.")]
    public Task<ToolResponse<BuildConfigurationInfo>> BuildConfigurationGet(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.BuildConfigurationGetAsync(ct),
            cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Build, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "build_configuration_set", Title = "Build Configuration Set", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Selects an existing Visual Studio solution build configuration, such as Debug or Release, and optionally its platform. Does not compile or launch the application; use build_and_get_errors, then debug_start to launch under the debugger. Returns true on success; failures set MCP isError with a message.")]
    public Task<ToolResponse<BuildConfigurationInfo>> BuildConfigurationSet(
        [Description("Existing solution configuration name, such as Debug or Release; matched case-insensitively.")] string configuration,
        [Description("Optional existing solution platform name, such as Any CPU or x64. Omit to select the first matching configuration regardless of platform.")] string? platform = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(configuration))
        {
            return Task.FromResult(FailWithCode<BuildConfigurationInfo>("Configuration is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new BuildConfigurationSetRequest { Configuration = configuration, Platform = platform };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.BuildConfigurationSetAsync(request, ct), cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "output_list_panes", Title = "Output List Panes", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists Visual Studio output panes. Returns pane names as an array of strings.")]
    public Task<ToolResponse<OutputPaneListResult>> OutputListPanes(string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default) =>
        DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.OutputListPanesAsync(ct),
            cancellationToken);

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "output_write", Title = "Output Write", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Writes text to a Visual Studio output pane. Returns true on success; failures set MCP isError with a message.")]
    public Task<ToolResponse<OutputReadResult>> OutputWrite(string text, string? paneName = null, bool activate = false, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (text is null)
        {
            return Task.FromResult(FailWithCode<OutputReadResult>("Text is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new OutputWriteRequest
        {
            PaneName = paneName,
            Text = text,
            Activate = activate
        };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.OutputWriteAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "output_clear", Title = "Output Clear", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Clears a Visual Studio output pane. Returns true on success; failures set MCP isError with a message.")]
    public Task<ToolResponse<OutputReadResult>> OutputClear(string? paneName = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        var request = new OutputPaneRequest { PaneName = paneName };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.OutputClearAsync(request, ct),
            cancellationToken);
    }

}
