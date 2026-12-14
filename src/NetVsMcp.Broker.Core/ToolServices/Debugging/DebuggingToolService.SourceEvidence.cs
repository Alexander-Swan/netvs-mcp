using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Debugging;

internal sealed partial class DebuggingToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Debug, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "debug_source_evidence", Title = "Inspect Paused Source Checksums", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Compares engine SHA-256 checksums at a paused thread's top instruction with exact disk bytes and immutable Roslyn editor text, including unsaved text/encoding. Requires current expectedStopId/expectedGeneration/expectedProcessId; threadId targets that process's thread without changing selection. Returns location and separate disk/editor statuses; includeChecksums adds hashes, encoding and editor version. Reads at most 8 MiB/source; never loads symbols, downloads source, evaluates functions, guesses paths or executes. Missing/legacy checksums and unsupported engines remain unavailable without fallback. Loaded symbols/filenames alone do not prove a source match. Preserves pagination, truncation, unavailable evidence and distinct identities.")]
    public Task<ToolResponse<DebugSourceEvidenceResult>> DebugSourceEvidence(string expectedStopId, long expectedGeneration,
        int expectedProcessId, int? threadId = null, string? sessionId = null, string? solutionName = null, string? solutionPath = null,
        CancellationToken cancellationToken = default, bool includeChecksums = false)
    {
        if (string.IsNullOrWhiteSpace(expectedStopId) || expectedStopId.Length > 200 || expectedGeneration < 0 || expectedProcessId < 1 || threadId is <= 0)
            return Task.FromResult(FailWithCode<DebugSourceEvidenceResult>("Supply the current pause/generation and positive process/thread IDs.", ToolErrorCodes.InvalidRequest));
        return DispatchValueAsync(sessionId, solutionName, solutionPath,
            (connection, ct) => connection.DebugSourceEvidenceAsync(new(expectedStopId, expectedGeneration, expectedProcessId, threadId), ct), cancellationToken);
    }

}
