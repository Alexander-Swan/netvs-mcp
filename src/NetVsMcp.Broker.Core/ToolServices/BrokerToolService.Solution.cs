using NetVsMcp.Contracts;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.IO;
using System.Xml.Linq;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;
using NetVsMcp.Contracts.Projects;

namespace NetVsMcp.Broker.Services;

internal sealed partial class BrokerToolService
{
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "solution_info", Title = "Get Solution Info", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns solution metadata from a routed Visual Studio session.")]
    public async Task<ToolResponse<SolutionInfoResult>> SolutionInfo(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var target = CreateTarget(sessionId, solutionName, solutionPath);
        var dispatch = await _runtime.Dispatcher.DispatchAsync(
            target,
            static (connection, ct) => connection.SolutionInfoAsync(ct),
            cancellationToken);

        var response = ToValueToolResponse(dispatch);
        AuditToolResult(nameof(SolutionInfo), target, response.Success, dispatch.Session?.SessionId, response.Message, dispatch.FailureReason.ToString());
        return response;
    }
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "solution_open", Title = "Solution Open", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Opens a solution in a routed Visual Studio session.")]
    public Task<ToolResponse<SolutionInfoResult>> SolutionOpen(
        string path,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(path) is { } validation)
        {
            return Task.FromResult(ToolResponse<SolutionInfoResult>.Fail(validation));
        }

        var request = new SolutionOpenRequest { Path = path.Trim() };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.SolutionOpenAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "solution_close", Title = "Solution Close", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Closes the open solution in a routed Visual Studio session.")]
    public Task<ToolResponse<SolutionInfoResult>> SolutionClose(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.SolutionCloseAsync(ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "project_list", Title = "List Projects", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns an array of project names and paths, with loaded=false for unloaded projects. Compact output.")]
    public Task<ToolResponse<ProjectListResult>> ProjectList(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.ProjectListAsync(ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "solution_add_project", Title = "Solution Add Project", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Adds an existing project file to the routed Visual Studio solution.")]
    public Task<ToolResponse<ProjectInfo>> SolutionAddProject(
        string projectPath,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateRequiredPath(projectPath) is { } validation)
        {
            return Task.FromResult(ToolResponse<ProjectInfo>.Fail(validation));
        }

        var request = new SolutionAddProjectRequest { ProjectPath = projectPath.Trim() };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.SolutionAddProjectAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "solution_remove_project", Title = "Solution Remove Project", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes a project from the routed Visual Studio solution.")]
    public Task<ToolResponse<ProjectInfo>> SolutionRemoveProject(
        string projectName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateProjectName(projectName) is { } validation)
        {
            return Task.FromResult(ToolResponse<ProjectInfo>.Fail(validation));
        }

        var request = new ProjectInfoRequest { ProjectName = projectName.Trim() };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.SolutionRemoveProjectAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "project_info", Title = "Get Project Info", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns project metadata from a routed Visual Studio session.")]
    public Task<ToolResponse<ProjectInfo?>> ProjectInfo(
        string projectName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateProjectName(projectName) is { } validation)
        {
            return Task.FromResult(ToolResponse<ProjectInfo?>.Fail(validation));
        }

        var request = new ProjectInfoRequest { ProjectName = projectName.Trim() };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.ProjectInfoAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "project_add_file", Title = "Project Add File", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Adds an existing file to a project in the routed Visual Studio solution. Compact output.")]
    public Task<ToolResponse<ProjectInfo>> ProjectAddFile(
        string projectName,
        string filePath,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateProjectName(projectName) is { } projectValidation)
        {
            return Task.FromResult(ToolResponse<ProjectInfo>.Fail(projectValidation));
        }

        if (ValidateRequiredPath(filePath) is { } pathValidation)
        {
            return Task.FromResult(ToolResponse<ProjectInfo>.Fail(pathValidation));
        }

        var request = new ProjectFileRequest
        {
            ProjectName = projectName.Trim(),
            FilePath = filePath.Trim()
        };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.ProjectAddFileAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "startup_project_get", Title = "Get Startup Project", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns startup project metadata from a routed Visual Studio session.")]
    public Task<ToolResponse<StartupProjectResult>> StartupProjectGet(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.StartupProjectGetAsync(ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "solution_overview", Title = "Get Solution Overview", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns solution, projects, startupProject, and likely testProjects directly. Project rows contain names, paths, and unloaded status when applicable. Compact output.")]
    public Task<ToolResponse<SolutionOverviewResult>> SolutionOverview(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var solution = await connection.SolutionInfoAsync(ct);
                var projects = await connection.ProjectListAsync(ct);
                var startup = await connection.StartupProjectGetAsync(ct);
                var testProjects = projects.Projects
                    .Where(project => IsLikelyTestProject(project.Name) || IsLikelyTestProject(project.UniqueName) || IsLikelyTestProject(project.FullName))
                    .ToArray();
                return new SolutionOverviewResult(solution, projects, startup, testProjects);
            },
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "project_dependencies", Title = "Get Project Dependencies", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns declared target frameworks, project reference paths, and package references with declared versions. Compact output.")]
    public Task<ToolResponse<ProjectDependenciesResult>> ProjectDependencies(
        string projectName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateProjectName(projectName) is { } validation)
        {
            return Task.FromResult(ToolResponse<ProjectDependenciesResult>.Fail(validation));
        }

        var request = new ProjectInfoRequest { ProjectName = projectName.Trim() };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var project = await connection.ProjectInfoAsync(request, ct);
                var projectPath = project?.FullName;
                if (StringGuard.IsNullOrWhiteSpace(projectPath) || !File.Exists(projectPath))
                {
                    throw new FileNotFoundException("The project file is unavailable.");
                }

                var dependencies = ReadProjectDependencies(projectPath!);
                return new ProjectDependenciesResult(
                    project,
                    dependencies.TargetFrameworks,
                    dependencies.ProjectReferences,
                    dependencies.PackageReferences);
            },
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "startup_project_set", Title = "Startup Project Set", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Sets the startup project in a routed Visual Studio session.")]
    public Task<ToolResponse<StartupProjectResult>> StartupProjectSet(
        string projectName,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateProjectName(projectName) is { } validation)
        {
            return Task.FromResult(ToolResponse<StartupProjectResult>.Fail(validation));
        }

        var request = new StartupProjectSetRequest { ProjectName = projectName.Trim() };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.StartupProjectSetAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.Admin, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "project_remove_file", Title = "Project Remove File", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes a file item from a project and leaves the file on disk. Compact output. Returns true on success.")]
    public Task<ToolResponse<ProjectFileResult>> ProjectRemoveFile(string projectName, string filePath, string? sessionId = null, string? solutionName = null, string? solutionPath = null, CancellationToken cancellationToken = default)
    {
        if (StringGuard.IsNullOrWhiteSpace(projectName))
        {
            return Task.FromResult(FailWithCode<ProjectFileResult>("Project name is required.", ToolErrorCodes.InvalidRequest));
        }

        if (StringGuard.IsNullOrWhiteSpace(filePath))
        {
            return Task.FromResult(FailWithCode<ProjectFileResult>("File path is required.", ToolErrorCodes.InvalidRequest));
        }

        var request = new ProjectFileRequest
        {
            ProjectName = projectName,
            FilePath = filePath
        };
        return DispatchValueAsync(sessionId, solutionName, solutionPath, (connection, ct) => connection.ProjectRemoveFileAsync(request, ct), cancellationToken);
    }

    private static string? ValidateProjectName(string? projectName)
    {
        return StringGuard.IsNullOrWhiteSpace(projectName)
            ? "Project name is required."
            : null;
    }

    private static bool IsLikelyTestProject(string? value)
    {
        return !StringGuard.IsNullOrWhiteSpace(value) &&
            (value.Contains(".Tests", StringComparison.OrdinalIgnoreCase) ||
             value.Contains("Test", StringComparison.OrdinalIgnoreCase));
    }
    private static ProjectDependencyReadResult ReadProjectDependencies(string projectPath)
    {
        var document = XDocument.Load(projectPath);
        var targetFrameworks = document.Descendants()
            .Where(element => element.Name.LocalName is "TargetFramework" or "TargetFrameworks")
            .SelectMany(element => (element.Value ?? string.Empty).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries).Select(value => value.Trim()).Where(value => value.Length > 0))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();

        var projectReferences = document.Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element =>
            {
                var include = element.Attribute("Include")?.Value ?? string.Empty;
                var name = Path.GetFileNameWithoutExtension(include);
                return new ProjectDependencyInfo(
                    StringGuard.IsNullOrWhiteSpace(name) ? include : name,
                    null,
                    include);
            })
            .Where(reference => !StringGuard.IsNullOrWhiteSpace(reference.Name))
            .ToArray();

        var packageReferences = document.Descendants()
            .Where(element => element.Name.LocalName == "PackageReference")
            .Select(element =>
            {
                var include = element.Attribute("Include")?.Value ?? string.Empty;
                var version = element.Attribute("Version")?.Value ??
                    element.Elements().FirstOrDefault(child => child.Name.LocalName == "Version")?.Value;
                return new ProjectDependencyInfo(include, version, null);
            })
            .Where(reference => !StringGuard.IsNullOrWhiteSpace(reference.Name))
            .ToArray();

        return new ProjectDependencyReadResult(targetFrameworks, projectReferences, packageReferences);
    }

    private sealed record ProjectDependencyReadResult(
        IReadOnlyCollection<string> TargetFrameworks,
        IReadOnlyCollection<ProjectDependencyInfo> ProjectReferences,
        IReadOnlyCollection<ProjectDependencyInfo> PackageReferences);
}
