using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Automation;
using NetVsMcp.Contracts.Build;
using NetVsMcp.Contracts.Navigation;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Diagnostics;

[McpServerToolType]
internal sealed partial class DiagnosticsToolService : BrokerToolServiceBase
{
    private readonly BrokerToolService _tools;
    internal DiagnosticsToolService(BrokerToolService tools, BrokerRuntime runtime, IInspectionResponseFormatter formatter, DialogAutomationCoordinator dialogs)
        : base(runtime, formatter, dialogs) => _tools = tools;
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "errors_list", Title = "Errors List", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists errors and warnings from the routed VS session. Diagnostics are grouped as errors/warnings/messages, each with position=file:line:column and description. Empty groups are omitted; version/range/pagination evidence remains. Build composites also return buildId/outcome.")]
    public async Task<ToolResponse<ErrorListResult>> ErrorsList(
        bool includeWarnings = true,
        int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (maxItems < 1)
        {
            return ToolResponse<ErrorListResult>.Fail("Max items must be greater than zero.");
        }

        var request = new ErrorListRequest
        {
            IncludeWarnings = includeWarnings,
            MaxItems = maxItems
        };

        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            CreateTarget(sessionId, solutionName, solutionPath),
            (connection, ct) => connection.ErrorsListAsync(request, ct),
            cancellationToken);

        var response = ToValueToolResponse(dispatch);
        AuditToolResult(nameof(ErrorsList), CreateTarget(sessionId, solutionName, solutionPath), response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }

    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "diagnostics_for_document", Title = "Diagnostics For Document", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Filters routed diagnostics to one document path. Diagnostics are grouped as errors/warnings/messages, each with position=file:line:column and description. Empty groups are omitted; version/range/pagination evidence remains. Build composites also return buildId/outcome.")]
    public Task<ToolResponse<DiagnosticsForDocumentResult>> DiagnosticsForDocument(
        [Description(DocumentPathParameterDescription)]
        string? documentPath = null,
        bool includeWarnings = true,
        int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(documentPath) is { } validation)
        {
            return Task.FromResult(ToolResponse<DiagnosticsForDocumentResult>.Fail(validation));
        }

        if (maxItems < 1)
        {
            return Task.FromResult(ToolResponse<DiagnosticsForDocumentResult>.Fail("Max items must be greater than zero."));
        }

        var normalizedPath = documentPath!.Trim();
        var request = new ErrorListRequest
        {
            IncludeWarnings = includeWarnings,
            // Older VSIX versions also support this request. Fetch before limiting so
            // unrelated errors cannot consume the requested document's result budget.
            MaxItems = int.MaxValue
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var solution = await connection.SolutionInfoAsync(ct);
                var solutionDirectory = StringGuard.IsNullOrWhiteSpace(solution.Path) ? null : Path.GetDirectoryName(solution.Path);
                var targetPath = NormalizeDiagnosticPath(normalizedPath, solutionDirectory)
                    ?? throw new ArgumentException("Use an absolute documentPath or open a solution to resolve a relative path.");
                var errors = await connection.ErrorsListAsync(request, ct);
                var items = errors.Items
                    .Where(item => string.Equals(NormalizeDiagnosticPath(item.File, solutionDirectory), targetPath, StringComparison.OrdinalIgnoreCase))
                    .Take(maxItems)
                    .ToArray();
                return new DiagnosticsForDocumentResult(normalizedPath, items);
            },
            cancellationToken);
    }


    private static string? NormalizeDiagnosticPath(string? path, string? solutionDirectory)
    {
        if (StringGuard.IsNullOrWhiteSpace(path))
            return null;
        try
        {
            var normalized = path.Trim().Replace('\\', Path.DirectorySeparatorChar).Replace('/', Path.DirectorySeparatorChar);
            if (!Path.IsPathRooted(normalized))
            {
                if (StringGuard.IsNullOrWhiteSpace(solutionDirectory))
                    return null;
                normalized = Path.Combine(solutionDirectory, normalized);
            }
            return Path.GetFullPath(normalized);
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }


    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "diagnostics_binding_errors", Title = "Diagnostics Binding Errors", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns binding diagnostics when a VSIX diagnostics backend is available. Diagnostics are grouped as errors/warnings/messages, each with position=file:line:column and description. Empty groups are omitted; version/range/pagination evidence remains. Build composites also return buildId/outcome.")]
    public Task<ToolResponse<AutomationResult>> DiagnosticsBindingErrors(string? target = null, int timeoutMilliseconds = 5000, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (timeoutMilliseconds <= 0)
        {
            return Task.FromResult(FailWithCode<AutomationResult>("Timeout must be greater than zero.", ToolErrorCodes.InvalidRequest));
        }

        var request = new AutomationRequest
        {
            ToolName = "diagnostics_binding_errors",
            Target = target,
            TimeoutMilliseconds = timeoutMilliseconds
        };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.DiagnosticsBindingErrorsAsync(request, ct), cancellationToken);
    }

}
