using System.Runtime.CompilerServices;
using NetVsMcp.Contracts.Projects;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Testing;

namespace NetVsMcp.Broker.Core.ToolServices.Testing;

internal sealed partial class TestingToolService : BrokerToolServiceBase
{
    private Task<ToolResponse<TestOperationResult>> RunExplorerTestsAsync(string? projectName, string? filter,
        string? sessionId, string? solutionName, string? solutionPath, CancellationToken cancellationToken,
        [CallerMemberName] string toolName = "", bool singleCase = false)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var request = new TestExplorerRequest { ProjectName = NormalizeOptional(projectName), Filter = NormalizeOptional(filter), SingleCase = singleCase, RunId = Guid.NewGuid().ToString("N") };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, async (connection, _) =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Keep the run RPC alive while a separate, ownership-scoped recovery RPC
            // requests cancellation. Canceling its wait alone cannot confirm IDE stop.
            var running = connection.TestExplorerRunAsync(request, CancellationToken.None);
            if (!cancellationToken.CanBeCanceled) return await running;
            using var signal = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            try
            {
                var canceled = Task.Delay(Timeout.Infinite, signal.Token);
                if (await Task.WhenAny(running, canceled) == canceled)
                {
                    while (!running.IsCompleted)
                    {
                        if (await connection.TestExplorerCancelAsync(request, CancellationToken.None)) break;
                        await Task.WhenAny(running, Task.Delay(100));
                    }
                }
                return await running;
            }
            finally { await signal.CancelAsync(); }
        }, CancellationToken.None, toolName: toolName,
            unsupportedByVsixMessage: "Test Explorer is unavailable in the selected session; no CLI fallback was started.");
    }


    private async Task<ToolResponse<TestRunAndGetResultsResult>> RunExplorerCompositeAsync(string? projectName, string? filter,
        string? sessionId, string? solutionName, string? solutionPath, CancellationToken ct)
    {
        var result = await RunExplorerTestsAsync(projectName, filter, sessionId, solutionName, solutionPath, ct, nameof(TestRunAndGetResults));
        return new(result.Success, result.Value is null ? null : new(result.Value, result.Value), result.Message, result.Metadata);
    }

}
