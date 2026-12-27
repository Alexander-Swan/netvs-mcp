namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>build_and_get_errors</c>.</summary>
internal sealed class BuildAndGetErrors(
    bool? includeWarnings = null,
    Number? maxItems = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "build_and_get_errors",
        ("includeWarnings", includeWarnings),
        ("maxItems", maxItems),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>build_cancel</c>.</summary>
internal sealed class BuildCancel(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "build_cancel",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>build_configuration_get</c>.</summary>
internal sealed class BuildConfigurationGet(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "build_configuration_get",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>build_configuration_set</c>.</summary>
internal sealed class BuildConfigurationSet(
    string configuration,
    string? platform = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "build_configuration_set",
        ("configuration", configuration),
        ("platform", platform),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>build_project</c>.</summary>
internal sealed class BuildProject(
    string projectName,
    bool? waitForBuildToFinish = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "build_project",
        ("projectName", projectName),
        ("waitForBuildToFinish", waitForBuildToFinish),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>build_solution</c>.</summary>
internal sealed class BuildSolution(
    bool? waitForBuildToFinish = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "build_solution",
        ("waitForBuildToFinish", waitForBuildToFinish),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>build_status</c>.</summary>
internal sealed class BuildStatus(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "build_status",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>clean_solution</c>.</summary>
internal sealed class CleanSolution(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "clean_solution",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>package_restore</c>.</summary>
internal sealed class PackageRestore(
    string? projectName = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "package_restore",
        ("projectName", projectName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>rebuild_solution</c>.</summary>
internal sealed class RebuildSolution(
    bool? waitForBuildToFinish = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "rebuild_solution",
        ("waitForBuildToFinish", waitForBuildToFinish),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
