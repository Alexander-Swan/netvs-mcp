namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>test_coverage_file</c>.</summary>
internal sealed class TestCoverageFile(
    string runId,
    string path,
    Number? offset = null,
    Number? maxLines = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "test_coverage_file",
        ("runId", runId),
        ("path", path),
        ("offset", offset),
        ("maxLines", maxLines),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>test_coverage_results</c>.</summary>
internal sealed class TestCoverageResults(
    string runId,
    Number? offset = null,
    Number? maxFiles = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "test_coverage_results",
        ("runId", runId),
        ("offset", offset),
        ("maxFiles", maxFiles),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>test_coverage_run</c>.</summary>
internal sealed class TestCoverageRun(
    string projectName,
    string? filter = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "test_coverage_run",
        ("projectName", projectName),
        ("filter", filter),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>test_debug</c>.</summary>
internal sealed class TestDebug(
    string? projectName = null,
    string? filter = null,
    Number? attachTimeoutSeconds = null,
    bool? noBuild = null,
    string? configuration = null,
    string? framework = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string? backend = null)
    : ToolCall(
        "test_debug",
        ("projectName", projectName),
        ("filter", filter),
        ("attachTimeoutSeconds", attachTimeoutSeconds),
        ("noBuild", noBuild),
        ("configuration", configuration),
        ("framework", framework),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("backend", backend));

/// <summary>Calls <c>test_discover</c>.</summary>
internal sealed class TestDiscover(
    string? projectName = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string? backend = null)
    : ToolCall(
        "test_discover",
        ("projectName", projectName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("backend", backend));

/// <summary>Calls <c>test_results_page</c>.</summary>
internal sealed class TestResultsPage(
    string runId,
    Number? offset = null,
    Number? maxItems = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "test_results_page",
        ("runId", runId),
        ("offset", offset),
        ("maxItems", maxItems),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>test_run</c>.</summary>
internal sealed class TestRun(
    string? projectName = null,
    string? filter = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string? backend = null)
    : ToolCall(
        "test_run",
        ("projectName", projectName),
        ("filter", filter),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("backend", backend));

/// <summary>Calls <c>test_run_and_get_results</c>.</summary>
internal sealed class TestRunAndGetResults(
    string? projectName = null,
    string? filter = null,
    string? runId = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null,
    string? backend = null)
    : ToolCall(
        "test_run_and_get_results",
        ("projectName", projectName),
        ("filter", filter),
        ("runId", runId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath),
        ("backend", backend));
