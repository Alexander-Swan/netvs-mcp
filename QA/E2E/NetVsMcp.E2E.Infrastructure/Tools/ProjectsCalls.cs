namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>Calls <c>git_context</c>.</summary>
internal sealed class GitContext(
    string? rootPath = null,
    Number? maxFiles = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "git_context",
        ("rootPath", rootPath),
        ("maxFiles", maxFiles),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>nuget_install</c>.</summary>
internal sealed class NugetInstall(
    string projectName,
    string packageId,
    string? version = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "nuget_install",
        ("projectName", projectName),
        ("packageId", packageId),
        ("version", version),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>nuget_list</c>.</summary>
internal sealed class NugetList(
    string? projectName = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "nuget_list",
        ("projectName", projectName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>nuget_search</c>.</summary>
internal sealed class NugetSearch(
    string query,
    Number? maxResults = null,
    bool? includePrerelease = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "nuget_search",
        ("query", query),
        ("maxResults", maxResults),
        ("includePrerelease", includePrerelease),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>nuget_uninstall</c>.</summary>
internal sealed class NugetUninstall(
    string projectName,
    string packageId,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "nuget_uninstall",
        ("projectName", projectName),
        ("packageId", packageId),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>nuget_update</c>.</summary>
internal sealed class NugetUpdate(
    string projectName,
    string packageId,
    string? version = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "nuget_update",
        ("projectName", projectName),
        ("packageId", packageId),
        ("version", version),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>project_add_file</c>.</summary>
internal sealed class ProjectAddFile(
    string projectName,
    string filePath,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "project_add_file",
        ("projectName", projectName),
        ("filePath", filePath),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>project_add_reference</c>.</summary>
internal sealed class ProjectAddReference(
    string projectName,
    string reference,
    string? referenceType = null,
    string? hintPath = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "project_add_reference",
        ("projectName", projectName),
        ("reference", reference),
        ("referenceType", referenceType),
        ("hintPath", hintPath),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>project_dependencies</c>.</summary>
internal sealed class ProjectDependencies(
    string projectName,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "project_dependencies",
        ("projectName", projectName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>project_info</c>.</summary>
internal sealed class ProjectInfo(
    string projectName,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "project_info",
        ("projectName", projectName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>project_list</c>.</summary>
internal sealed class ProjectList(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "project_list",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>project_remove_file</c>.</summary>
internal sealed class ProjectRemoveFile(
    string projectName,
    string filePath,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "project_remove_file",
        ("projectName", projectName),
        ("filePath", filePath),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>project_remove_reference</c>.</summary>
internal sealed class ProjectRemoveReference(
    string projectName,
    string reference,
    string? referenceType = null,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "project_remove_reference",
        ("projectName", projectName),
        ("reference", reference),
        ("referenceType", referenceType),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>solution_add_project</c>.</summary>
internal sealed class SolutionAddProject(
    string projectPath,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "solution_add_project",
        ("projectPath", projectPath),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>solution_close</c>.</summary>
internal sealed class SolutionClose(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "solution_close",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>solution_info</c>.</summary>
internal sealed class SolutionInfo(string? sessionId = null, string? solutionName = null, string? solutionPath = null)
    : ToolCall(
        "solution_info",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>solution_open</c>.</summary>
internal sealed class SolutionOpen(
    string path,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "solution_open",
        ("path", path),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>solution_overview</c>.</summary>
internal sealed class SolutionOverview(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "solution_overview",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>solution_remove_project</c>.</summary>
internal sealed class SolutionRemoveProject(
    string projectName,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "solution_remove_project",
        ("projectName", projectName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>startup_project_get</c>.</summary>
internal sealed class StartupProjectGet(
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "startup_project_get",
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));

/// <summary>Calls <c>startup_project_set</c>.</summary>
internal sealed class StartupProjectSet(
    string projectName,
    string? sessionId = null,
    string? solutionName = null,
    string? solutionPath = null)
    : ToolCall(
        "startup_project_set",
        ("projectName", projectName),
        ("sessionId", sessionId),
        ("solutionName", solutionName),
        ("solutionPath", solutionPath));
