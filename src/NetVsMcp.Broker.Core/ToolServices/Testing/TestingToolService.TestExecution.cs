using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Projects;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Testing;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Testing;

[McpServerToolType]
internal sealed partial class TestingToolService : BrokerToolServiceBase
{
    private readonly BrokerToolService _tools;
    internal TestingToolService(BrokerToolService tools, BrokerRuntime runtime, IInspectionResponseFormatter formatter, DialogAutomationCoordinator dialogs)
        : base(runtime, formatter, dialogs) => _tools = tools;
    [BrokerToolMetadata(BrokerToolCategory.Test, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "test_discover", Title = "Discover Tests", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Discovers tests using CLI by default. backend=test-explorer requires projectName and a built test project, queries native IDE cases, and returns testId/fullyQualifiedName for selecting a case with test_run or test_debug. Discovery has no filter argument. No implicit CLI fallback. Returns discovered entries directly with IDs and fully qualified names used by filters.")]
    public Task<ToolResponse<TestOperationResult>> TestDiscover(
        [Description(TestProjectDescription)]
        string? projectName = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        [Description(TestBackendDescription)] string? backend = null)
    {
        if (!ValidTestBackend(backend)) return Task.FromResult(FailWithCode<TestOperationResult>("backend must be cli or test-explorer.", ToolErrorCodes.InvalidRequest));
        if (backend == "test-explorer") return DispatchValueAsync(sessionId, solutionName, solutionPath,
            (connection, ct) => connection.TestExplorerDiscoverAsync(new TestExplorerRequest { ProjectName = NormalizeOptional(projectName) }, ct), cancellationToken,
            unsupportedByVsixMessage: "Test Explorer is unavailable in the selected session; no CLI fallback was started.");
        var request = new TestDiscoverRequest { ProjectName = NormalizeOptional(projectName) };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.TestDiscoverAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Test, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "test_run", Title = "Test Run", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Runs a single test case. Use test_run_and_get_results for multiple tests. Returns the test result directly, with failure evidence when available.")]
    public Task<ToolResponse<TestOperationResult>> TestRun(
        [Description(TestProjectDescription)]
        string? projectName = null,
        [Description("Required single-case selector. " + TestFilterDescription)]
        string? filter = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        [Description(TestBackendDescription)] string? backend = null)
    {
        if (!ValidTestBackend(backend)) return Task.FromResult(FailWithCode<TestOperationResult>("backend must be cli or test-explorer.", ToolErrorCodes.InvalidRequest));
        if (StringGuard.IsNullOrWhiteSpace(filter))
            return Task.FromResult(FailWithCode<TestOperationResult>("A single-test filter is required.", ToolErrorCodes.InvalidRequest));
        if (backend == "test-explorer") return RunExplorerTestsAsync(projectName, filter, sessionId, solutionName, solutionPath, cancellationToken, singleCase: true);
        if (!filter.Trim().StartsWith("FullyQualifiedName=", StringComparison.OrdinalIgnoreCase) ||
            filter.IndexOfAny(['&', '|', '~', '!']) >= 0)
            return Task.FromResult(FailWithCode<TestOperationResult>("Use an exact FullyQualifiedName filter for a single CLI test.", ToolErrorCodes.InvalidRequest));
        var request = new TestRunRequest
        {
            ProjectName = NormalizeOptional(projectName),
            Filter = NormalizeOptional(filter),
            SingleCase = true
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.TestRunAsync(request, ct),
            cancellationToken);
    }

    internal Task<ToolResponse<TestOperationResult>> TestResults(
        string? runId = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var request = new TestResultsRequest { RunId = NormalizeOptional(runId) };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.TestResultsAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Test, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "test_run_and_get_results", Title = "Test Run And Get Results", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Runs a test batch and returns the run ID, outcome, exit code, counts, and a small failure sample. Use test_results_page with the returned run ID and offset 0 for individual results.")]
    public Task<ToolResponse<TestRunAndGetResultsResult>> TestRunAndGetResults(
        [Description(TestProjectDescription)]
        string? projectName = null,
        [Description("Omit to run all tests in the selected scope. " + TestFilterDescription)]
        string? filter = null,
        [Description("Fallback run ID when the CLI runner omits one. Results bind to the run just started; Test Explorer ignores this argument and creates a fresh runId. Use test_results_page to read a retained run.")]
        string? runId = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default,
        [Description(TestBackendDescription)] string? backend = null)
    {
        if (!ValidTestBackend(backend)) return Task.FromResult(FailWithCode<TestRunAndGetResultsResult>("backend must be cli or test-explorer.", ToolErrorCodes.InvalidRequest));
        if (backend == "test-explorer") return RunExplorerCompositeAsync(projectName, filter, sessionId, solutionName, solutionPath, cancellationToken);
        var runRequest = new TestRunRequest
        {
            ProjectName = NormalizeOptional(projectName),
            Filter = NormalizeOptional(filter)
        };
        var resultsRequest = new TestResultsRequest { RunId = NormalizeOptional(runId) };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var run = await connection.TestRunAsync(runRequest, ct);
                // Updated extensions return a bounded first page. Avoid fetching the legacy
                // monolithic result; the run identity and nextOffset describe how to continue.
                if (run.NextOffset.HasValue) return new TestRunAndGetResultsResult(run, run);
                // Bind retrieval to this run; another caller must not substitute newer results.
                if (!StringGuard.IsNullOrWhiteSpace(run.RunId)) resultsRequest.RunId = run.RunId;
                var results = await connection.TestResultsAsync(resultsRequest, ct);
                return new TestRunAndGetResultsResult(run, results);
            },
            cancellationToken);
    }

}
