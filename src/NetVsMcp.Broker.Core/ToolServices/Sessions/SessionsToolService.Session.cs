using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Analytics;
using NetVsMcp.Contracts.Diagnostics;
using NetVsMcp.Contracts.Guides;
using NetVsMcp.Contracts.Ide;
using NetVsMcp.Contracts.Logging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Routing;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Sessions;

internal sealed partial class SessionsToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "vs_list_sessions", Title = "List Visual Studio Sessions", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists Visual Studio instances registered with the extension-hosted NetVsMcp router. Returns session context without duplicate solution names or routine capability/version lists. processId identifies Visual Studio, not a debuggee.")]
    public ToolResponse<IReadOnlyCollection<VsSessionInfo>> VsListSessions()
    {
        try
        {
            var response = ToolResponse<IReadOnlyCollection<VsSessionInfo>>.Ok(_runtime.Sessions.ListSessions());
            AuditToolResult(nameof(VsListSessions), null, response.Success, null, response.Message);
            return response;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<IReadOnlyCollection<VsSessionInfo>>(nameof(VsListSessions), ex);
        }
    }

    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false)]
    [McpServerTool(Name = "vs_get_status", Title = "Get NetVsMcp Router Status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns extension-hosted router endpoint, uptime, registration pipe, and registered Visual Studio session status.")]
    public ToolResponse<BrokerStatus> VsGetStatus()
    {
        try
        {
            var response = ToolResponse<BrokerStatus>.Ok(_runtime.GetStatus());
            AuditToolResult(nameof(VsGetStatus), null, response.Success, null, response.Message);
            return response;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<BrokerStatus>(nameof(VsGetStatus), ex);
        }
    }

    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "netvs_doctor", Title = "Run NetVsMcp Doctor", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Diagnoses extension-hosted router endpoint, registration pipe, registered sessions, and tool endpoint health. Returns healthy and the error and warning checks, successful ones included: passed is the result of a check, severity says how serious its failure is.")]
    public ToolResponse<BrokerDoctorResult> NetVsDoctor(string? sessionId = null)
    {
        try
        {
            var status = _runtime.GetStatus();
            var capabilities = CreateCapabilities();
            var checks = CreateDoctorChecks(status, capabilities).ToList();
            if (sessionId is not null)
            {
                var selected = status.Sessions.SingleOrDefault(s => s.Session.SessionId == sessionId);
                checks.Add(new("selected_session", BrokerDoctorSeverity.Error, selected?.Health == SessionHealth.Connected,
                    selected is null ? "Selected session is not registered; call vs_list_sessions."
                        : $"Selected session health: {selected.Health}. Feature availability is reported by each tool for the selected engine/backend."));
                checks.Add(new("selected_session_events", BrokerDoctorSeverity.Warning, _runtime.Sessions.Events.Find(sessionId) != null,
                    "An event stream is required for session event waits; otherwise status polling is used."));
            }
            var errorCount = checks.Count(check => check.Severity == BrokerDoctorSeverity.Error && !check.Passed);
            var warningCount = checks.Count(check => check.Severity == BrokerDoctorSeverity.Warning && !check.Passed);
            var healthy = errorCount == 0;
            var summary = healthy
                ? warningCount == 0
                    ? "NetVsMcp router and Visual Studio session health look good."
                    : $"NetVsMcp doctor found {warningCount} warning(s)."
                : $"NetVsMcp doctor found {errorCount} error(s) and {warningCount} warning(s).";

            var response = ToolResponse<BrokerDoctorResult>.Ok(new BrokerDoctorResult(
                healthy,
                summary,
                status,
                checks.ToArray()));
            AuditToolResult(nameof(NetVsDoctor), null, response.Success, null, response.Message);
            return response;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<BrokerDoctorResult>(nameof(NetVsDoctor), ex);
        }
    }


    private BrokerCapabilities CreateCapabilities()
    {
        var tools = BrokerToolService.DiscoveryDescriptors;
        return new BrokerCapabilities(
            _runtime.Options.McpEndpoint,
            tools,
            VisualStudioCapabilities);
    }


    private IEnumerable<BrokerDoctorCheck> CreateDoctorChecks(BrokerStatus status, BrokerCapabilities capabilities)
    {
        var sessions = status.Sessions.ToArray();
        var connectedCount = sessions.Count(session => session.Health == SessionHealth.Connected);
        var staleCount = sessions.Count(session => session.Health == SessionHealth.Stale);

        yield return new BrokerDoctorCheck(
            "broker_http_endpoint",
            BrokerDoctorSeverity.Error,
            _runtime.IsHttpEndpointRunning,
            _runtime.IsHttpEndpointRunning
                ? $"Router HTTP endpoint is listening at '{status.McpEndpoint}'."
                : $"Router HTTP endpoint is not listening at '{status.McpEndpoint}'.");

        yield return new BrokerDoctorCheck(
            "vsix_registration_pipe",
            BrokerDoctorSeverity.Error,
            _runtime.IsRegistrationPipeRunning,
            _runtime.IsRegistrationPipeRunning
                ? $"VSIX registration pipe is listening at '{status.PipeName}'."
                : $"VSIX registration pipe is not listening at '{status.PipeName}'.");

        yield return new BrokerDoctorCheck(
            "registered_sessions",
            BrokerDoctorSeverity.Warning,
            sessions.Length > 0,
            sessions.Length > 0
                ? $"{sessions.Length} Visual Studio session(s) are registered."
                : $"No Visual Studio sessions are registered. Enable the globally installed NetVsMcp Visual Studio extension, open a solution, and confirm the extension can reach the extension-hosted router pipe. Setup: {ProductLinks.VisualStudioExtensionSetupUrl}");

        yield return new BrokerDoctorCheck(
            "connected_sessions",
            BrokerDoctorSeverity.Warning,
            connectedCount > 0,
            connectedCount > 0
                ? $"{connectedCount} Visual Studio session(s) are connected."
                : "No registered Visual Studio session has a fresh heartbeat.");

        yield return new BrokerDoctorCheck(
            "stale_sessions",
            BrokerDoctorSeverity.Warning,
            staleCount == 0,
            staleCount == 0
                ? "No stale Visual Studio sessions are registered."
                : $"{staleCount} stale Visual Studio session(s) are registered; restart Visual Studio or wait for cleanup if routing is confusing.");

        var hasPendingRestartSettings =
            _runtime.PendingPort is not null ||
            !StringGuard.IsNullOrWhiteSpace(_runtime.PendingLogsDirectory) ||
            !StringGuard.IsNullOrWhiteSpace(_runtime.PendingSessionsDirectory);
        yield return new BrokerDoctorCheck(
            "pending_restart_settings",
            BrokerDoctorSeverity.Warning,
            !hasPendingRestartSettings,
            hasPendingRestartSettings
                ? "One or more persisted router settings will not take effect until the router restarts."
                : "No pending router settings require a restart.");

        yield return new BrokerDoctorCheck(
            "rpc_protocol",
            BrokerDoctorSeverity.Info,
            true,
            $"The extension-hosted router expects session RPC protocol major version {VsRpcProtocol.CurrentMajorVersion} ({VsRpcProtocol.CurrentVersion}); incompatible VSIX sessions are rejected during registration.");

        yield return new BrokerDoctorCheck(
            "mcp_client_config",
            BrokerDoctorSeverity.Info,
            true,
            $"Configure your MCP client with '{BrokerOptions.DefaultMcpServerName}' at '{_runtime.Options.McpEndpoint}'. Add optional '{BrokerOptions.DefaultMcpWebAutomationServerName}' at '{_runtime.Options.McpWebAutomationEndpoint}' only when you need ui_* or web_* tools.");

        var splitEndpointToolCount = capabilities.Tools.Count(tool => tool.McpEndpointPath != McpEndpointRouting.DefaultEndpointPath);
        yield return new BrokerDoctorCheck(
            "tool_endpoints",
            BrokerDoctorSeverity.Info,
            true,
            splitEndpointToolCount == 0
                ? "All NetVsMcp tools are served from the default MCP endpoint."
                : $"{splitEndpointToolCount} UI/browser automation tool(s) are served from '{McpEndpointRouting.WebAutomationEndpointPath}', not the default MCP endpoint.");
    }


    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: false)]
    [McpServerTool(Name = "get_help", Title = "List NetVsMcp Tools", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists tool/category/endpoint metadata. Filter by profile (all/manage/read/edit/build/debug/test) or query; compact omits descriptions. To reduce tools/list, configure the server URL with ?profile=debug or another profile.")]
    public ToolResponse<BrokerCapabilities> GetHelp(bool? requiresVisualStudioSession = null, string? profile = null, string? query = null, bool compact = false)
    {
        if (profile is not null && !ToolDiscoveryProfile.Names.Contains(profile.ToLowerInvariant()))
            return ToolResponse<BrokerCapabilities>.Fail("Unknown profile. Use all, manage, read, edit, build, debug, or test.");
        var tools = BrokerToolService.DiscoveryDescriptors
            .Where(tool => requiresVisualStudioSession is null || tool.RequiresVisualStudioSession == requiresVisualStudioSession.Value)
            .Where(tool => ToolDiscoveryProfile.Includes(profile, tool))
            .Where(tool => StringGuard.IsNullOrWhiteSpace(query) || tool.Name.Contains(query, StringComparison.OrdinalIgnoreCase) || tool.Description.Contains(query, StringComparison.OrdinalIgnoreCase))
            .Select(tool => compact ? tool with { Description = string.Empty, Title = null } : tool)
            .ToArray();
        var capabilities = new BrokerCapabilities(
            _runtime.Options.McpEndpoint,
            tools,
            VisualStudioCapabilities);

        // This catalog lists every tool the broker knows how to serve, not just the ones
        // reachable from whichever endpoint the caller is actually connected to — check each
        // tool's McpEndpointPath before assuming it is callable here. Tools whose
        // McpEndpointPath is "/mcp-wu" are only served from that separate opt-in endpoint and
        // will report ToolNotFound if called through the default "/mcp" connection; see the
        // automate-visual-studio best-practices guide and README for the second-server config
        // needed to reach them.
        var message = tools.Any(tool => tool.McpEndpointPath != McpEndpointRouting.DefaultEndpointPath)
            ? $"Some listed tools are only served from '{McpEndpointRouting.WebAutomationEndpointPath}', a separate opt-in endpoint, not this connection's endpoint. Check each tool's McpEndpointPath."
            : null;
        var response = ToolResponse<BrokerCapabilities>.Ok(capabilities, message);
        AuditToolResult(nameof(GetHelp), null, response.Success, null, response.Message);
        return response;
    }

    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false)]
    [McpServerTool(Name = "netvs_get_best_practices", Title = "Get NetVsMcp Best Practices", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Tells how to use these tools, including which calls depend on others. Without arguments, lists all bundled guides/files. Read the tool family's small entrypoint, then relevant references. guide and optional file return one file with only that guide's metadata.")]
    public ToolResponse<BestPracticeGuideToolResult> NetVsGetBestPractices(
        string? guide = null,
        string? file = null)
    {
        try
        {
            var response = _runtime.BestPracticeGuides.Read(guide, file);
            AuditToolResult(nameof(NetVsGetBestPractices), null, response.Success, null, response.Message);
            return response;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<BestPracticeGuideToolResult>(
                nameof(NetVsGetBestPractices),
                ex,
                requestPayload: new { guide, file });
        }
    }

    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false)]
    [McpServerTool(Name = "vs_get_usage_summary", Title = "Get Usage Analytics Summary", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns local aggregate-only NetVsMcp usage analytics grouped by day, week, month, tool, category, version, or supported combinations. Analytics never stores tool arguments, responses, source text, debugger values, output panes, or messages.")]
    public ToolResponse<ToolUsageSummaryResult> VsGetUsageSummary(
        string? fromDate = null,
        string? toDate = null,
        string groupBy = "day",
        string? toolName = null,
        string? category = null,
        string? appVersion = null,
        bool includeFailures = true)
    {
        try
        {
            var query = new ToolUsageSummaryQuery(
                fromDate,
                toDate,
                groupBy,
                NormalizeOptional(toolName),
                NormalizeOptional(category),
                NormalizeOptional(appVersion),
                includeFailures);
            var summary = _runtime.UsageAnalytics.Query(
                query,
                _runtime.UsageAnalyticsEnabled,
                _runtime.UsageAnalyticsRetentionDays);
            var response = ToolResponse<ToolUsageSummaryResult>.Ok(
                summary with { ToolName = query.ToolName, Category = query.Category, AppVersion = query.AppVersion });
            AuditToolResult(nameof(VsGetUsageSummary), null, response.Success, null, response.Message, requestPayload: query, responsePayload: response);
            return response;
        }
        catch (ArgumentException ex)
        {
            var response = FailWithCode<ToolUsageSummaryResult>(ex.Message, ToolErrorCodes.InvalidRequest);
            AuditToolResult(nameof(VsGetUsageSummary), null, response.Success, null, response.Message, failureReason: "InvalidRequest", level: BrokerLogLevel.Warning);
            return response;
        }
        catch (Exception ex)
        {
            var response = FailWithCode<ToolUsageSummaryResult>($"Usage analytics query failed: {ex.Message}", ToolErrorCodes.VisualStudioError);
            AuditToolResult(nameof(VsGetUsageSummary), null, response.Success, null, response.Message, failureReason: "AnalyticsFailure");
            return response;
        }
    }

    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "vs_get_session", Title = "Resolve Visual Studio Session", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Resolves a Visual Studio session using sessionId, solutionName, or solutionPath and returns its current router status. Returns session context without duplicate solution names or routine capability/version lists. processId identifies Visual Studio, not a debuggee.")]
    public ToolResponse<VsSessionStatus> VsGetSession(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null)
    {
        var request = new { sessionId, solutionName, solutionPath };
        try
        {
            var target = CreateTarget(sessionId, solutionName, solutionPath);
            var route = _runtime.Sessions.Resolve(target);
            if (!route.Success || route.Session is null)
            {
                var failure = new ToolResponse<VsSessionStatus>(
                    false,
                    default,
                    route.Message,
                    CreateRouteFailureMetadata(route));
                AuditToolResult(nameof(VsGetSession), target, failure.Success, null, failure.Message, route.FailureReason.ToString());
                return failure;
            }

            var status = GetSessionStatus(route.Session);
            var response = status is null
                ? ToolResponse<VsSessionStatus>.Fail($"Visual Studio session '{route.Session.SessionId}' is no longer registered.")
                : ToolResponse<VsSessionStatus>.Ok(status);
            AuditToolResult(nameof(VsGetSession), target, response.Success, route.Session.SessionId, response.Message);
            return response;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<VsSessionStatus>(nameof(VsGetSession), ex, requestPayload: request);
        }
    }

    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "vs_select_session", Title = "Select Visual Studio Session", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Resolves and returns a Visual Studio session using NetVsMcp session routing rules without storing global selection state. Returns true on success; failures set MCP isError with a message.")]
    public ToolResponse<VsSessionInfo> VsSelectSession(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null)
    {
        var request = new { sessionId, solutionName, solutionPath };
        try
        {
            var target = CreateTarget(sessionId, solutionName, solutionPath);
            var route = _runtime.Sessions.Resolve(target);
            if (!route.Success || route.Session is null)
            {
                var failure = new ToolResponse<VsSessionInfo>(
                    false,
                    default,
                    route.Message,
                    CreateRouteFailureMetadata(route));
                AuditToolResult(nameof(VsSelectSession), target, failure.Success, null, failure.Message, route.FailureReason.ToString());
                return failure;
            }

            var response = ToolResponse<VsSessionInfo>.Ok(route.Session);
            AuditToolResult(nameof(VsSelectSession), target, response.Success, route.Session.SessionId, response.Message);
            return response;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<VsSessionInfo>(nameof(VsSelectSession), ex, requestPayload: request);
        }
    }

    [BrokerToolMetadata(BrokerToolCategory.Broker, requiresVisualStudioSession: false)]
    [McpServerTool(Name = "vs_ping", Title = "Ping Router or Session", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns lightweight extension-hosted router health and optional routed Visual Studio session status.")]
    public ToolResponse<BrokerPing> VsPing(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null)
    {
        var request = new { sessionId, solutionName, solutionPath };
        try
        {
            if (!HasRoutingFields(sessionId, solutionName, solutionPath))
            {
                var brokerOnlyResponse = ToolResponse<BrokerPing>.Ok(CreatePing(null));
                AuditToolResult(nameof(VsPing), null, brokerOnlyResponse.Success, null, brokerOnlyResponse.Message);
                return brokerOnlyResponse;
            }

            var target = CreateTarget(sessionId, solutionName, solutionPath);
            var route = _runtime.Sessions.Resolve(target);
            if (!route.Success || route.Session is null)
            {
                var failure = new ToolResponse<BrokerPing>(
                    false,
                    default,
                    route.Message,
                    CreateRouteFailureMetadata(route));
                AuditToolResult(nameof(VsPing), target, failure.Success, null, failure.Message, route.FailureReason.ToString());
                return failure;
            }

            var status = GetSessionStatus(route.Session);
            var response = ToolResponse<BrokerPing>.Ok(CreatePing(status));
            AuditToolResult(nameof(VsPing), target, response.Success, route.Session.SessionId, response.Message);
            return response;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<BrokerPing>(nameof(VsPing), ex, requestPayload: request);
        }
    }

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: false, CompactOutput = true)]
    [McpServerTool(Name = "vs_launch_instance", Title = "Launch Visual Studio", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Obsolete: avoid it and start Visual Studio yourself, for example with devenv.exe from your shell; it then appears in vs_list_sessions. Launches devenv.exe with an optional solution and waits for router registration. Uses the normal profile/global extension unless experimental=true selects /rootsuffix Exp. Returns registered session ID string.")]
    public async Task<ToolResponse<VsLaunchInstanceResult>> VsLaunchInstance(
        string? solutionPath = null,
        bool experimental = false,
        string? edition = null,
        int timeoutSeconds = 60,
        CancellationToken cancellationToken = default)
    {
        var request = new { solutionPath, experimental, edition, timeoutSeconds };
        try
        {
            var result = await _runtime.Launcher.LaunchAsync(solutionPath, experimental, edition, timeoutSeconds, cancellationToken);
            var response = result.Success
                ? ToolResponse<VsLaunchInstanceResult>.Ok(result)
                : new ToolResponse<VsLaunchInstanceResult>(false, result, result.Message);
            AuditToolResult(
                nameof(VsLaunchInstance),
                null,
                response.Success,
                result.Session?.SessionId,
                response.Message,
                requestPayload: request,
                responsePayload: response);
            return response;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            return AuditBrokerException<VsLaunchInstanceResult>(nameof(VsLaunchInstance), ex, requestPayload: request);
        }
    }

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "vs_context_snapshot", Title = "Get Visual Studio Context Snapshot", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns the routed session, solution path, active document, selection, and debugger state.")]
    public Task<ToolResponse<VsContextSnapshotResult>> VsContextSnapshot(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchDebugValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, session, ct) =>
            {
                var status = await connection.GetStatusAsync(ct);
                var activeDocument = await connection.GetActiveDocumentAsync(ct);
                return new VsContextSnapshotResult(
                    status.Value,
                    await connection.SolutionInfoAsync(ct),
                    activeDocument.Value,
                    await connection.SelectionGetAsync(ct),
                    await _runtime.DialogOperations.ReadDebugStateAsync(session, connection, ct),
                    null, null, null);
            },
            cancellationToken);
    }


    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "execute_command", Title = "Execute Visual Studio Command", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Executes a Visual Studio command in a routed session. Returns true.")]
    public Task<ToolResponse<ExecuteCommandResult>> ExecuteCommand(
        string commandName,
        string? arguments = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (StringGuard.IsNullOrWhiteSpace(commandName))
        {
            return Task.FromResult(ToolResponse<ExecuteCommandResult>.Fail("Command name is required."));
        }

        var request = new ExecuteCommandRequest
        {
            CommandName = commandName.Trim(),
            Arguments = NormalizeOptional(arguments)
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.ExecuteCommandAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "get_status", Title = "Get Visual Studio Session Status", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns Visual Studio session status through a routed session. Returns session context without duplicate solution names or routine capability/version lists. processId identifies Visual Studio, not a debuggee.")]
    public async Task<ToolResponse<VsSessionInfo>> GetStatus(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var target = CreateTarget(sessionId, solutionName, solutionPath);
        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            target,
            static (connection, ct) => connection.GetStatusAsync(ct),
            cancellationToken);

        var response = ToToolResponse(dispatch);
        AuditToolResult(nameof(GetStatus), target, response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }


    private VsSessionStatus? GetSessionStatus(VsSessionInfo session)
    {
        return _runtime.Sessions.ListSessionStatuses()
            .SingleOrDefault(status => string.Equals(
                status.Session.SessionId,
                session.SessionId,
                StringComparison.OrdinalIgnoreCase));
    }

    private BrokerPing CreatePing(VsSessionStatus? targetSession)
    {
        return new BrokerPing(
            ServerTimeUtc: DateTimeOffset.UtcNow,
            IsRunning: _runtime.IsHttpEndpointRunning,
            McpEndpoint: _runtime.Options.McpEndpoint,
            PipeName: _runtime.Options.PipeName,
            Uptime: DateTimeOffset.UtcNow - _runtime.StartedUtc,
            RegisteredSessionCount: _runtime.Sessions.ListSessions().Count,
            TargetSession: targetSession);
    }

}
