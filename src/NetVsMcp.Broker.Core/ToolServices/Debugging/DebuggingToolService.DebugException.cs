using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Debugging;

internal sealed partial class DebuggingToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_exception", Title = "Inspect Current Exception Evidence", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Reads current-pause exception notifications guarded by expectedStopId/expectedGeneration. Returns category/type/description/code, throwing process/thread, notification kind, known unhandled status and optional throwing-thread top source position. A thrown notification leaves future handling unknown. Never evaluates $exception properties or changes settings. noException identifies ordinary pauses; unavailable means no captured engine evidence. Use explicit routing with multiple sessions. Preserves truncation, unavailable evidence and distinct identities.")]
    public Task<ToolResponse<DebugExceptionResult>> DebugException(string expectedStopId, long expectedGeneration,
        string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(expectedStopId) || expectedStopId.Length > 200 || expectedGeneration < 0)
            return Task.FromResult(FailWithCode<DebugExceptionResult>("A current stopId (up to 200 characters) and nonnegative generation are required.", ToolErrorCodes.InvalidRequest));
        var request = new DebugExceptionRequest { ExpectedStopId = expectedStopId, ExpectedGeneration = expectedGeneration };
        return DispatchValueAsync(sessionId, solutionName, solutionPath,
            (connection, ct) => connection.DebugExceptionAsync(request, ct), cancellationToken);
    }

}
