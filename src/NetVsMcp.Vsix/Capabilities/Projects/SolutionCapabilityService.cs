using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using EnvDTE;
using EnvDTE80;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Build;
using NetVsMcp.Vsix.Capabilities.Shared;
using NetVsMcp.Vsix.Capabilities.Testing;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Capabilities.Projects;

internal sealed partial class SolutionCapabilityService : ISolutionCapabilityService
{
    private const string DotnetExecutable = "dotnet";

    private readonly AsyncPackage package;
    private readonly TestResultStore testResults = new();
    private readonly NetVsMcp.Contracts.Sessions.SessionEventBuffer? events;

    /// <summary>Runs the attach to a test host, so that the debugger service knows what the session debugs.</summary>
    internal Action<Action> AttachToTestHost { get; set; } = attach => attach();

    public SolutionCapabilityService(AsyncPackage package, NetVsMcp.Contracts.Sessions.SessionEventBuffer? events = null)
    {
        this.package = package;
        this.events = events;
    }

    public async Task<SolutionInfoResult> GetSolutionInfoAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var solution = dte.Solution;
        var path = EmptyToNull(solution?.FullName);
        var projects = EnumerateProjects(solution).ToArray();
        var startupProject = GetStartupProjectNames(dte).FirstOrDefault();

        return new SolutionInfoResult(
            string.IsNullOrWhiteSpace(path) ? null : Path.GetFileNameWithoutExtension(path),
            path,
            !string.IsNullOrWhiteSpace(path),
            projects.Length,
            startupProject);
    }

    public async Task<SolutionInfoResult> OpenSolutionAsync(SolutionOpenRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.Path))
        {
            throw new ArgumentException("Solution path is required.", nameof(request));
        }

        var path = Path.GetFullPath(request.Path.Trim());
        if (!File.Exists(path))
        {
            throw new FileNotFoundException("Solution file was not found.", path);
        }

        // Opening closes the solution that is open now.
        await WaitBeforeCloseAsync(cancellationToken);
        var dte = await GetDteAsync();
        dte.Solution.Open(path);
        return await GetSolutionInfoAsync(cancellationToken);
    }

    public async Task<SolutionInfoResult> CloseSolutionAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        await WaitBeforeCloseAsync(cancellationToken);
        var dte = await GetDteAsync();
        dte.Solution.Close();
        return await GetSolutionInfoAsync(cancellationToken);
    }

    private async Task WaitBeforeCloseAsync(CancellationToken cancellationToken)
    {
        await Navigation.SolutionLoadWaiter.WaitBeforeCloseAsync(
            () => Navigation.SolutionLoadWaiter.WaitAsync(package, cancellationToken));
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
    }

    public async Task<ProjectListResult> ListProjectsAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var projects = EnumerateProjects(dte.Solution)
            .Select(ProjectInfoFromProject)
            .ToArray();

        return new ProjectListResult(projects);
    }

    public async Task<ProjectInfo> AddProjectAsync(SolutionAddProjectRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.ProjectPath))
        {
            throw new ArgumentException("Project path is required.", nameof(request));
        }

        var projectPath = Path.GetFullPath(request.ProjectPath.Trim());
        if (!File.Exists(projectPath))
        {
            throw new FileNotFoundException("Project file was not found.", projectPath);
        }

        var dte = await GetDteAsync();
        var project = dte.Solution.AddFromFile(projectPath)
            ?? throw new InvalidOperationException("Visual Studio did not return an added project.");

        return ProjectInfoFromProject(project);
    }

    public async Task<ProjectInfo> RemoveProjectAsync(ProjectInfoRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.ProjectName))
        {
            throw new ArgumentException("Project name is required.", nameof(request));
        }

        var dte = await GetDteAsync();
        var project = FindProject(dte.Solution, request.ProjectName)
            ?? throw new ArgumentException($"Project '{request.ProjectName}' was not found or is unsupported.");
        var info = ProjectInfoFromProject(project);
        dte.Solution.Remove(project);
        return info;
    }

    public async Task<ProjectInfo?> GetProjectInfoAsync(ProjectInfoRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.ProjectName))
        {
            throw new ArgumentException("Project name is required.", nameof(request));
        }

        var dte = await GetDteAsync();
        var project = FindProject(dte.Solution, request.ProjectName);
        return project is null ? null : ProjectInfoFromProject(project);
    }

    public async Task<ProjectInfo> AddFileAsync(ProjectFileRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.ProjectName))
        {
            throw new ArgumentException("Project name is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.FilePath))
        {
            throw new ArgumentException("File path is required.", nameof(request));
        }

        var dte = await GetDteAsync();
        var filePath = SolutionFilePath(SolutionDirectory(dte), request.FilePath.Trim());
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("File was not found.", filePath);
        }

        var project = FindProject(dte.Solution, request.ProjectName)
            ?? throw new ArgumentException($"Project '{request.ProjectName}' was not found or is unsupported.");

        // Visual Studio answers a duplicate with a modal "already a linked file" dialog instead of an error.
        if (FindProjectItem(project.ProjectItems, filePath) is { } existing)
        {
            throw new ArgumentException(
                $"'{GetProjectItemPath(existing) ?? filePath}' is already in project '{request.ProjectName}'. " +
                "Remove it first with project_remove_file, or add a file with a different name.",
                nameof(request));
        }
        await WaitForProjectFileReloadAsync(TryGetProjectPath(project), cancellationToken);
        project.ProjectItems.AddFromFile(filePath);
        return ProjectInfoFromProject(project);
    }

    public async Task<ProjectFileResult> RemoveFileAsync(ProjectFileRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.ProjectName))
        {
            throw new ArgumentException("Project name is required.", nameof(request));
        }

        if (string.IsNullOrWhiteSpace(request.FilePath))
        {
            throw new ArgumentException("File path is required.", nameof(request));
        }

        var dte = await GetDteAsync();
        var project = FindProject(dte.Solution, request.ProjectName)
            ?? throw new ArgumentException($"Project '{request.ProjectName}' was not found or is unsupported.");
        // A path is relative to the solution, as for project_add_file. A bare file name still finds its item.
        var item = FindProjectItem(project.ProjectItems, SolutionFilePath(SolutionDirectory(dte), request.FilePath.Trim()))
            ?? FindProjectItem(project.ProjectItems, request.FilePath.Trim());
        if (item is null)
        {
            return new ProjectFileResult(false, "File was not found in the project.", ProjectInfoFromProject(project), request.FilePath);
        }

        var itemPath = GetProjectItemPath(item) ?? request.FilePath;
        await WaitForProjectFileReloadAsync(TryGetProjectPath(project), cancellationToken);
        item.Remove();
        TrySaveProject(project);
        return new ProjectFileResult(true, "File removed from project.", ProjectInfoFromProject(project), itemPath);
    }

    public async Task<ProjectReferenceResult> AddReferenceAsync(ProjectReferenceRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var project = ResolveProject(dte, request.ProjectName);
        var projectPath = RequireProjectPath(project);
        await SaveBeforeEditingProjectFileAsync(project, projectPath, cancellationToken);
        var projectFile = ProjectFileXml.Load(projectPath);
        var root = projectFile.Document.Root ?? throw new InvalidOperationException("Project file has no root element.");
        var referenceType = NormalizeReferenceType(request.ReferenceType);
        var referenceItemName = referenceType == "project" ? "ProjectReference" : "Reference";
        var include = ResolveReferenceInclude(projectPath, request.Reference, referenceType,
            SolutionDirectory(dte), name => FindSolutionProjectPath(dte, name));

        if (!HasItem(root, referenceItemName, include, Path.GetDirectoryName(projectPath)!))
        {
            projectFile.AddItem(referenceItemName, include, referenceType == "assembly" ? EmptyToNull(request.HintPath) : null);
            projectFile.Save(projectPath);
            NotifyProjectFileChanged(projectPath);
        }

        return new ProjectReferenceResult(true, "Reference added.", ProjectInfoFromProject(project), include, referenceType);
    }

    public async Task<ProjectReferenceResult> RemoveReferenceAsync(ProjectReferenceRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var project = ResolveProject(dte, request.ProjectName);
        var projectPath = RequireProjectPath(project);
        await SaveBeforeEditingProjectFileAsync(project, projectPath, cancellationToken);
        var projectFile = ProjectFileXml.Load(projectPath);
        var root = projectFile.Document.Root ?? throw new InvalidOperationException("Project file has no root element.");
        var referenceType = NormalizeReferenceType(request.ReferenceType);
        var referenceItemName = referenceType == "project" ? "ProjectReference" : "Reference";
        var resolvedInclude = TryResolveReferenceInclude(projectPath, request.Reference, referenceType,
            SolutionDirectory(dte), name => FindSolutionProjectPath(dte, name));
        var references = FindReferences(root, referenceItemName, request.Reference, Path.GetDirectoryName(projectPath)!, resolvedInclude);
        var removed = references.Length;
        if (removed > 0)
        {
            projectFile.RemoveItems(references);
            projectFile.Save(projectPath);
            NotifyProjectFileChanged(projectPath);
        }

        return new ProjectReferenceResult(
            removed > 0,
            removed > 0 ? "Reference removed." : "Reference was not found.",
            ProjectInfoFromProject(project),
            request.Reference,
            referenceType);
    }

    public async Task<NugetListResult> ListNugetPackagesAsync(NugetListRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var requestedProject = EmptyToNull(request.ProjectName);
        var projects = requestedProject is null
            ? EnumerateProjects(dte.Solution).ToArray()
            : [ResolveProject(dte, requestedProject)];
        var packages = new List<NugetPackageInfo>();

        foreach (var project in projects)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var projectPath = EmptyToNull(GetProjectFullName(project));
            if (projectPath is null || !File.Exists(projectPath))
            {
                continue;
            }

            var document = XDocument.Load(projectPath);
            var versions = new NetVsMcp.Broker.Services.PackageVersions(projectPath, document);
            foreach (var element in document.Descendants().Where(element => element.Name.LocalName == "PackageReference"))
            {
                var id = element.Attribute("Include")?.Value ??
                    element.Attribute("Update")?.Value;
                if (string.IsNullOrWhiteSpace(id))
                {
                    continue;
                }

                packages.Add(new NugetPackageInfo(
                    id!,
                    versions.VersionOf(element) ?? string.Empty,
                    GetProjectName(project) ?? string.Empty,
                    projectPath));
            }
        }

        return new NugetListResult(packages);
    }

    public async Task<NugetSearchResult> SearchNugetPackagesAsync(NugetSearchRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            throw new ArgumentException("Query is required.", nameof(request));
        }

        var maxResults = request.MaxResults <= 0 ? 20 : Math.Min(request.MaxResults, 100);
        var prerelease = request.IncludePrerelease ? "true" : "false";
        var url = $"https://azuresearch-usnc.nuget.org/query?q={Uri.EscapeDataString(request.Query.Trim())}&take={maxResults}&prerelease={prerelease}";
        string json;
        using (var client = new System.Net.WebClient())
        using (cancellationToken.Register(client.CancelAsync))
        {
            json = await client.DownloadStringTaskAsync(new Uri(url));
        }
        using var document = JsonDocument.Parse(json);
        var packages = new List<NugetPackageInfo>();
        foreach (var item in document.RootElement.GetProperty("data").EnumerateArray())
        {
            var id = item.GetProperty("id").GetString();
            if (string.IsNullOrWhiteSpace(id))
            {
                continue;
            }

            var version = item.TryGetProperty("version", out var versionElement)
                ? versionElement.GetString()
                : string.Empty;
            packages.Add(new NugetPackageInfo(id!, version ?? string.Empty, string.Empty, string.Empty));
        }

        return new NugetSearchResult(packages);
    }

    public Task<NugetMutationResult> InstallNugetPackageAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) =>
        MutateNugetPackageAsync(request, "install", cancellationToken);

    public Task<NugetMutationResult> UpdateNugetPackageAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) =>
        MutateNugetPackageAsync(request, "update", cancellationToken);

    public Task<NugetMutationResult> UninstallNugetPackageAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken) =>
        MutateNugetPackageAsync(request, "uninstall", cancellationToken);

    private async Task<NugetMutationResult> MutateNugetPackageAsync(
        NugetPackageMutationRequest request,
        string operation,
        CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.PackageId))
        {
            throw new ArgumentException("Package id is required.", nameof(request));
        }

        var dte = await GetDteAsync();
        var project = ResolveProject(dte, request.ProjectName);
        var projectPath = RequireProjectPath(project);
        var version = EmptyToNull(request.Version);
        await SaveBeforeEditingProjectFileAsync(project, projectPath, cancellationToken);
        var arguments = operation == "uninstall"
            ? $"remove {QuoteArgument(projectPath)} package {QuoteArgument(request.PackageId)}"
            : CreateDotnetAddPackageArguments(projectPath, request.PackageId, version);
        var process = await RunProcessAsync(
            DotnetExecutable,
            arguments,
            Path.GetDirectoryName(projectPath) ?? Environment.CurrentDirectory,
            cancellationToken);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        NotifyProjectFileChanged(projectPath);

        return new NugetMutationResult(
            process.ExitCode == 0,
            process.ExitCode == 0
                ? $"NuGet package {operation} completed for {request.PackageId}."
                : CreateProcessFailureMessage($"NuGet package {operation} failed for {request.PackageId}", process),
            ProjectInfoFromProject(project),
            request.PackageId,
            version ?? string.Empty,
            process.ExitCode);
    }

    public async Task<StartupProjectResult> GetStartupProjectAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var startupProjects = GetStartupProjectNames(dte).ToArray();
        return new StartupProjectResult(startupProjects, startupProjects.Length > 1);
    }

    public async Task<StartupProjectResult> SetStartupProjectAsync(StartupProjectSetRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        if (string.IsNullOrWhiteSpace(request.ProjectName))
        {
            throw new ArgumentException("Project name is required.", nameof(request));
        }

        var dte = await GetDteAsync();
        var project = FindProject(dte.Solution, request.ProjectName)
            ?? throw new ArgumentException($"Project '{request.ProjectName}' was not found or is unsupported.");

        dte.Solution.SolutionBuild.StartupProjects = new[] { project.UniqueName };
        return new StartupProjectResult([project.UniqueName], false);
    }

    public async Task<TestOperationResult> DiscoverTestsAsync(TestDiscoverRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var target = ResolveTestTarget(dte, request.ProjectName);
        var process = await RunProcessAsync(
            DotnetExecutable,
            $"test {QuoteArgument(target.Path)} --list-tests",
            target.WorkingDirectory,
            cancellationToken);
        var tests = ParseListedTests(process.StandardOutput, target.ProjectName);

        return new TestOperationResult(
            supported: process.ExitCode == 0,
            message: process.ExitCode == 0
                ? $"CLI discovery found {tests.Count} test(s) from {target.DisplayName}. This does not query Test Explorer."
                : CreateProcessFailureMessage("Test discovery failed", process),
            tests: tests,
            results: [], outcome: process.ExitCode == 0 ? "completed" : "runnerFailed", runnerExitCode: process.ExitCode);
    }

    public async Task<TestOperationResult> RunTestsAsync(TestRunRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        EnsureNoExplorerRun();

        var dte = await GetDteAsync();
        var target = ResolveTestTarget(dte, request.ProjectName);
        var runId = Guid.NewGuid().ToString("N");
        if (request.CollectCoverage && string.IsNullOrWhiteSpace(request.ProjectName))
            throw new ArgumentException("Coverage requires an explicit projectName.");
        var filter = EmptyToNull(request.Filter);
        if (request.SingleCase)
        {
            if (filter is null) throw new ArgumentException("A single-test filter is required.");
            var discovery = await RunProcessAsync(DotnetExecutable,
                $"test {QuoteArgument(target.Path)} --list-tests --filter {QuoteArgument(filter)}",
                target.WorkingDirectory, cancellationToken).ConfigureAwait(false);
            if (discovery.ExitCode != 0)
                throw new InvalidOperationException(CreateProcessFailureMessage("Single-test discovery failed", discovery));
            if (ParseListedTests(discovery.StandardOutput, target.ProjectName).Count != 1)
                throw new ArgumentException("The selector must match exactly one CLI test case.");
        }
        var resultsDirectory = Path.Combine(Path.GetTempPath(), "NetVsMcp", "TestResults", runId);
        Directory.CreateDirectory(resultsDirectory);

        var arguments = new StringBuilder()
            .Append("test ")
            .Append(QuoteArgument(target.Path))
            .Append(" --logger ")
            .Append(QuoteArgument($"trx;LogFileName={runId}.trx"))
            .Append(" --results-directory ")
            .Append(QuoteArgument(resultsDirectory));
        if (request.SingleCase) arguments.Append(" --no-build");
        if (request.CollectCoverage) arguments.Append(" --collect ").Append(QuoteArgument("XPlat Code Coverage"));

        if (filter is not null)
        {
            arguments
                .Append(" --filter ")
                .Append(QuoteArgument(filter));
        }

        try
        {
            events?.Publish("test.accepted", operationId: runId);
            var process = await RunProcessAsync(
                DotnetExecutable,
                arguments.ToString(),
                target.WorkingDirectory,
                cancellationToken).ConfigureAwait(false);
            var resultPath = Path.Combine(resultsDirectory, $"{runId}.trx");
            var results = File.Exists(resultPath)
                ? ParseTrxResults(resultPath)
                : Array.Empty<TestResultInfo>();

            var result = new TestOperationResult(
                supported: process.ExitCode == 0 || results.Count > 0,
                message: process.ExitCode == 0
                    ? $"CLI run produced {results.Count} test result(s) from {target.DisplayName}. RunId: {runId}."
                    : CreateProcessFailureMessage($"Test run failed for {target.DisplayName}. RunId: {runId}", process),
                tests: [],
                results: results, runId: runId, outcome: TrxResultReader.Classify(process.ExitCode, results), runnerExitCode: process.ExitCode,
                coverage: request.CollectCoverage ? CoberturaCoverageReader.Read(runId, resultsDirectory) : null);

            var retained = await Task.Run(() => testResults.Add(result, target.Path), CancellationToken.None).ConfigureAwait(false);
            if (request.CollectCoverage && retained.Coverage is null)
                throw new InvalidOperationException("Requested coverage was lost while retaining test results.");
            events?.Publish("test.completed", operationId: runId);
            return retained;
        }
        catch
        {
            events?.Publish("test.outcomeUnknown", operationId: runId);
            throw;
        }
        finally
        {
            // GetTestResultsAsync serves results from the bounded in-memory run history,
            // never re-reads from disk, so it's safe to clean this run's directory up right
            // away rather than letting %TEMP%\NetVsMcp\TestResults accumulate one directory per
            // test_run call for the lifetime of the VS process. Best-effort: a locked/in-use
            // file shouldn't fail the whole test run.
            TryDeleteDirectory(resultsDirectory);
        }
    }

    private static void TryDeleteDirectory(string path)
    {
        try
        {
            if (Directory.Exists(path))
            {
                Directory.Delete(path, recursive: true);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Trace.TraceInformation("NetVsMcp: failed to clean up test-run temp directory '{0}': {1}", path, ex.Message);
        }
    }

    public async Task<TestDebugResult> DebugTestAsync(TestDebugRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        EnsureNoExplorerRun();

        if (string.IsNullOrWhiteSpace(request.ProjectName) || string.IsNullOrWhiteSpace(request.Framework))
            throw new ArgumentException("test_debug requires projectName and framework to identify one project/target framework before starting a runner.");

        var filter = EmptyToNull(request.Filter);
        if (filter is null)
        {
            return new TestDebugResult(
                false,
                "A test filter is required so test_debug does not start every test under the debugger.",
                EmptyToNull(request.ProjectName),
                null,
                null,
                null,
                attachTimeoutSeconds: Math.Max(1, Math.Min(request.AttachTimeoutSeconds, 120)));
        }

        var dte = await GetDteAsync();
        if (dte.Debugger.CurrentMode != dbgDebugMode.dbgDesignMode)
            throw new InvalidDebuggerStateException("test_debug requires a Visual Studio session in design mode. Select an idle session; the existing debug target will not be stopped or replaced.");
        var target = ResolveTestTarget(dte, request.ProjectName);
        var timeoutSeconds = Math.Max(1, Math.Min(request.AttachTimeoutSeconds, 120));
        var timeout = TimeSpan.FromSeconds(timeoutSeconds);
        var arguments = CreateTestDebugArguments(target.Path, filter, request);
        var commandLine = $"{DotnetExecutable} {arguments}";

        var process = StartDebugTestProcess(DotnetExecutable, arguments.ToString(), target.WorkingDirectory);
        System.Diagnostics.Process? testHost = null;
        var attached = false;
        try
        {
            testHost = await Task.Run(() => FindDebugTestHostAsync(process, timeout, cancellationToken), cancellationToken).ConfigureAwait(false);
            if (testHost is null)
            {
                return new TestDebugResult(
                    false,
                    $"No unique, verified descendant testhost was available within {timeout.TotalSeconds:0} second(s). Select one test project/framework; unrelated processes are never attach candidates.",
                    target.ProjectName,
                    filter,
                    null,
                    null,
                    process.Id,
                    SafeProcessName(process),
                    commandLine,
                    target.WorkingDirectory,
                    target.Path,
                    timeoutSeconds);
            }

            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            if (dte.Debugger.CurrentMode != dbgDebugMode.dbgDesignMode || process.HasExited || testHost.HasExited)
                throw new InvalidOperationException("The selected Visual Studio session or owned test process changed before attach. Reconcile session state before retrying.");
            var localProcess = FindLocalDebuggerProcess(dte, testHost.Id);
            if (localProcess is null)
            {
                return new TestDebugResult(
                    false,
                    $"Visual Studio did not expose testhost process '{testHost.Id}' for debugger attach.",
                    target.ProjectName,
                    filter,
                    testHost.Id,
                    SafeProcessName(testHost),
                    process.Id,
                    SafeProcessName(process),
                    commandLine,
                    target.WorkingDirectory,
                    target.Path,
                    timeoutSeconds);
            }

            AttachToTestHost(() => AttachDebugger(localProcess));
            attached = true;
            return new TestDebugResult(
                true,
                $"Started '{target.DisplayName}' with VSTEST_HOST_DEBUG=1 and attached to testhost process '{testHost.Id}'.",
                target.ProjectName,
                filter,
                testHost.Id,
                SafeProcessName(testHost),
                process.Id,
                SafeProcessName(process),
                commandLine,
                target.WorkingDirectory,
                target.Path,
                timeoutSeconds);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Runtime.InteropServices.COMException or System.Management.ManagementException or System.ComponentModel.Win32Exception or UnauthorizedAccessException or System.Security.SecurityException)
        {
            return new TestDebugResult(
                false,
                $"Unable to attach Visual Studio to the testhost process: {ex.Message}",
                target.ProjectName,
                filter,
                testHost?.Id,
                testHost is null ? null : SafeProcessName(testHost),
                process.Id,
                SafeProcessName(process),
                commandLine,
                target.WorkingDirectory,
                target.Path,
                timeoutSeconds);
        }
        finally
        {
            // Cancellation and failed attaches must not leave an owned host waiting forever.
            if (!attached) await Task.Run(() =>
            {
                if (testHost is not null) TryKill(testHost);
                CleanupDebugTestProcesses(process);
            }).ConfigureAwait(false);
            testHost?.Dispose();
            process.Dispose();
        }
    }

    public Task<TestOperationResult> GetTestResultsAsync(TestResultsRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var runId = EmptyToNull(request.RunId);
        if (testResults.Get(runId) is { } captured)
        {
            return Task.FromResult(captured);
        }
        if (explorerInstance?.Current(runId) is { } running) return Task.FromResult(running);
        return Task.FromResult(TestOperationResult.Unsupported(
            runId is null
                ? "No test results have been captured by this VSIX session yet."
                : $"No retained test results were found for runId '{runId}'. Reconcile state rather than rerunning tests merely to recover output."));
    }

    public Task<NetVsMcp.Contracts.Testing.TestResultPage> GetTestResultPageAsync(NetVsMcp.Contracts.Testing.TestResultsPageRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (explorerInstance?.Current(request.RunId) is { } active)
        {
            if (request.Offset != 0) throw new ArgumentException("An active test run has no retained pages yet.");
            return Task.FromResult(new NetVsMcp.Contracts.Testing.TestResultPage(request.RunId, active.Backend, active.Outcome,
                null, 0, 0, 0, null, false, DateTimeOffset.UtcNow, Array.Empty<NetVsMcp.Contracts.Projects.TestResultInfo>()));
        }
        return Task.FromResult(testResults.Page(request));
    }

    public async Task<PackageRestoreResult> RestorePackagesAsync(PackageRestoreRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var projectName = EmptyToNull(request.ProjectName);
        var target = ResolveTestTarget(dte, projectName);
        ProjectInfo? project = null;
        if (projectName is not null)
        {
            var dteProject = FindProject(dte.Solution, projectName);
            project = dteProject is null ? null : ProjectInfoFromProject(dteProject);
        }

        var process = await RunProcessAsync(
            DotnetExecutable,
            $"restore {QuoteArgument(target.Path)}",
            target.WorkingDirectory,
            cancellationToken);

        return new PackageRestoreResult(
            process.ExitCode == 0,
            process.ExitCode == 0
                ? $"Restored packages for {target.DisplayName}."
                : CreateProcessFailureMessage($"Package restore failed for {target.DisplayName}", process),
            project,
            process.ExitCode);
    }

    private static Project ResolveProject(DTE2 dte, string projectName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (string.IsNullOrWhiteSpace(projectName))
        {
            throw new ArgumentException("Project name is required.", nameof(projectName));
        }

        return FindProject(dte.Solution, projectName)
            ?? throw new ArgumentException($"Project '{projectName}' was not found or is unsupported.");
    }

    private static string RequireProjectPath(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var projectPath = EmptyToNull(GetProjectFullName(project));
        if (projectPath is null || !File.Exists(projectPath))
        {
            throw new InvalidOperationException($"Project '{GetProjectName(project) ?? project.UniqueName}' does not have a project file path.");
        }

        return projectPath;
    }

    private static string NormalizeReferenceType(string? referenceType)
    {
        var normalized = string.IsNullOrWhiteSpace(referenceType)
            ? "assembly"
            : referenceType!.Trim().ToLowerInvariant();
        if (normalized is "assembly" or "project")
        {
            return normalized;
        }

        throw new ArgumentException("Reference type must be 'assembly' or 'project'.", nameof(referenceType));
    }

    internal static string ResolveReferenceInclude(string projectPath, string reference, string referenceType,
        string? solutionDirectory = null, Func<string, string?>? findSolutionProjectPath = null)
    {
        if (string.IsNullOrWhiteSpace(reference))
        {
            throw new ArgumentException("Reference is required.", nameof(reference));
        }

        var trimmed = reference.Trim();
        if (referenceType != "project")
        {
            return trimmed;
        }

        var projectDirectory = Path.GetDirectoryName(projectPath) ?? Environment.CurrentDirectory;
        var fullReferencePath = ResolveProjectReferencePath(projectDirectory, solutionDirectory, trimmed, findSolutionProjectPath);
        if (SameText(fullReferencePath, Path.GetFullPath(projectPath)))
        {
            throw new ArgumentException("A project cannot reference itself.", nameof(reference));
        }

        return GetRelativePath(projectDirectory, fullReferencePath);
    }

    // A project reference may name a solution project, or give a project file path that is absolute,
    // relative to the referencing project, or relative to the solution. The resolved file must exist,
    // so a bare name is never written as an unloadable Include.
    internal static string ResolveProjectReferencePath(string projectDirectory, string? solutionDirectory, string reference,
        Func<string, string?>? findSolutionProjectPath)
    {
        var solutionProjectPath = findSolutionProjectPath?.Invoke(reference);
        if (!string.IsNullOrEmpty(solutionProjectPath) && File.Exists(solutionProjectPath))
        {
            return Path.GetFullPath(solutionProjectPath);
        }

        var candidates = new List<string>();
        if (Path.IsPathRooted(reference))
        {
            candidates.Add(Path.GetFullPath(reference));
        }
        else
        {
            candidates.Add(Path.GetFullPath(Path.Combine(projectDirectory, reference)));
            if (!string.IsNullOrEmpty(solutionDirectory))
            {
                candidates.Add(Path.GetFullPath(Path.Combine(solutionDirectory, reference)));
            }
        }

        return candidates.FirstOrDefault(File.Exists)
            ?? throw new ArgumentException(
                $"Project reference '{reference}' was not found. Pass a project name from the solution, or an existing project file path (absolute, relative to the project, or relative to the solution).",
                nameof(reference));
    }

    private static string CreateDotnetAddPackageArguments(string projectPath, string packageId, string? version)
    {
        var arguments = new StringBuilder()
            .Append("add ")
            .Append(QuoteArgument(projectPath))
            .Append(" package ")
            .Append(QuoteArgument(packageId));
        if (!string.IsNullOrWhiteSpace(version))
        {
            arguments
                .Append(" --version ")
                .Append(QuoteArgument(version!));
        }

        return arguments.ToString();
    }

    internal static bool HasItem(XElement root, string itemName, string include, string projectDirectory)
    {
        return root.Descendants()
            .Where(element => element.Name.LocalName == itemName)
            .Any(element => SameItem(itemName, element.Attribute("Include")?.Value, include, projectDirectory));
    }

    internal static XElement[] FindReferences(XElement root, string itemName, string reference, string projectDirectory,
        string? resolvedInclude = null)
    {
        var normalizedReference = reference.Trim();
        var items = root.Descendants()
            .Where(element => element.Name.LocalName == itemName && element.Attribute("Include") is not null)
            .ToArray();
        var matches = items
            .Where(element => SameItem(itemName, Include(element), normalizedReference, projectDirectory) ||
                SameItem(itemName, Include(element), resolvedInclude, projectDirectory))
            .ToArray();
        if (matches.Length == 0)
        {
            matches = items.Where(element => MatchesReferenceName(Include(element), normalizedReference)).ToArray();
            var includes = matches.Select(Include).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (includes.Length > 1)
                throw new ArgumentException(
                    $"'{normalizedReference}' matches {includes.Length} references: {string.Join("; ", includes)}. Pass one of them exactly.",
                    nameof(reference));
        }

        return matches;
    }

    private static string Include(XElement item) => item.Attribute("Include")!.Value;

    private static bool SameText(string value, string? other) => string.Equals(value, other, StringComparison.OrdinalIgnoreCase);

    // A project file can be written with other slashes, "." segments or an absolute path and still be the same file.
    private static bool SameItem(string itemName, string? include, string? other, string projectDirectory) =>
        include is not null && other is not null &&
        (SameText(include, other) || (itemName == "ProjectReference" &&
            FullPath(include, projectDirectory) is { } path && SameText(path, FullPath(other, projectDirectory))));

    /// <summary>Null when only MSBuild can tell which file or files the text means.</summary>
    private static string? FullPath(string include, string projectDirectory)
    {
        if (include.IndexOfAny(['$', '@', '%', '*', '?', ';']) >= 0) return null;
        try
        {
            return Path.GetFullPath(Path.Combine(projectDirectory, include.Trim()));
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return null;
        }
    }

    // The name may leave out the folder, the file extension, and an assembly's version and key. Only a real file
    // extension is cut off: "System.Core" is a name of its own, not "System" with an extension.
    private static bool MatchesReferenceName(string include, string name)
    {
        var fileName = Path.GetFileName(include.Split(',')[0].Trim());
        if (SameText(fileName, name)) return true;
        var extension = Path.GetExtension(fileName);
        var isFile = SameText(extension, ".dll") || SameText(extension, ".exe") ||
            extension.EndsWith("proj", StringComparison.OrdinalIgnoreCase);
        return isFile && SameText(Path.GetFileNameWithoutExtension(fileName), name);
    }

    // Tools that rewrite the project file on disk (references, dotnet add/remove package) must not save the
    // project afterwards: Visual Studio has not reloaded the file yet, so Save would write its older model over
    // the change. Saving first keeps pending IDE edits, and the IDE then reloads the edited file.
    private static async Task SaveBeforeEditingProjectFileAsync(Project project, string projectPath, CancellationToken cancellationToken)
    {
        await WaitForProjectFileReloadAsync(projectPath, cancellationToken);
        // The wait returns without switching threads when no on-disk edit is pending.
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        TrySaveProject(project);

        // Visual Studio takes an edit right after its own save for a part of that save, and does not reload the file.
        var delay = ProjectFileReloadDelay(File.GetLastWriteTimeUtc(projectPath), DateTime.UtcNow);
        if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
    }

    // Visual Studio re-reads a project file edited on disk asynchronously (about a second). An IDE-side project
    // change made before that saves the previous model and silently reverts the on-disk edit, so project
    // changes wait until the last on-disk edit of that project has had time to load.
    internal static readonly TimeSpan ProjectFileReloadSettle = TimeSpan.FromSeconds(2);
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, DateTime> ProjectFileWrites =
        new(StringComparer.OrdinalIgnoreCase);

    internal static TimeSpan ProjectFileReloadDelay(DateTime writtenUtc, DateTime nowUtc)
    {
        var remaining = writtenUtc + ProjectFileReloadSettle - nowUtc;
        if (remaining <= TimeSpan.Zero) return TimeSpan.Zero;
        return remaining < ProjectFileReloadSettle ? remaining : ProjectFileReloadSettle;
    }

    private static async Task WaitForProjectFileReloadAsync(string? projectPath, CancellationToken cancellationToken)
    {
        if (projectPath is null || !ProjectFileWrites.TryGetValue(projectPath, out var writtenUtc)) return;
        var delay = ProjectFileReloadDelay(writtenUtc, DateTime.UtcNow);
        if (delay > TimeSpan.Zero) await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
    }

    private static string? TryGetProjectPath(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            return string.IsNullOrWhiteSpace(project.FullName) ? null : project.FullName;
        }
        catch (System.Runtime.InteropServices.COMException)
        {
            return null;
        }
    }

    // Make Visual Studio notice the on-disk edit now and remember when it happened (see ProjectFileReloadSettle).
    private static void NotifyProjectFileChanged(string projectPath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        ProjectFileWrites[projectPath] = DateTime.UtcNow;
        try
        {
            if (Package.GetGlobalService(typeof(Microsoft.VisualStudio.Shell.Interop.SVsFileChangeEx)) is Microsoft.VisualStudio.Shell.Interop.IVsFileChangeEx fileChange)
                fileChange.SyncFile(projectPath);
        }
        catch (System.Runtime.InteropServices.COMException)
        {
        }
    }

    private static void TrySaveProject(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        try
        {
            project.Save();
        }
        catch
        {
        }
    }

    private static string GetRelativePath(string relativeTo, string path)
    {
        var baseUri = new Uri(AppendDirectorySeparator(Path.GetFullPath(relativeTo)));
        var pathUri = new Uri(Path.GetFullPath(path));
        return Uri.UnescapeDataString(baseUri.MakeRelativeUri(pathUri).ToString())
            .Replace('/', Path.DirectorySeparatorChar);
    }

    private static string AppendDirectorySeparator(string path)
    {
        return path.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
            ? path
            : path + Path.DirectorySeparatorChar;
    }

    private async Task<DTE2> GetDteAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        return await package.GetServiceAsync(typeof(DTE)) as DTE2
            ?? throw new InvalidOperationException("Visual Studio DTE2 service is unavailable.");
    }

    internal static IEnumerable<Project> EnumerateProjects(Solution? solution)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (solution?.Projects is null)
        {
            yield break;
        }

        foreach (Project project in solution.Projects)
        {
            foreach (var child in EnumerateProject(project))
            {
                yield return child;
            }
        }
    }

    private static IEnumerable<Project> EnumerateProject(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        // VS adds this container once a file outside every project was opened; it is not a project of the solution.
        if (string.Equals(project.Kind, EnvDTE.Constants.vsProjectKindMisc, StringComparison.OrdinalIgnoreCase)) yield break;
        if (project.Kind != ProjectKinds.vsProjectKindSolutionFolder)
        {
            yield return project;
            yield break;
        }

        foreach (ProjectItem item in project.ProjectItems)
        {
            var subProject = item.SubProject;
            if (subProject is null)
            {
                continue;
            }

            foreach (var child in EnumerateProject(subProject))
            {
                yield return child;
            }
        }
    }

    private static Project? FindProject(Solution? solution, string projectName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        foreach (var project in EnumerateProjects(solution))
        {
            if (string.Equals(GetProjectName(project), projectName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(GetProjectUniqueName(project), projectName, StringComparison.OrdinalIgnoreCase)
                || string.Equals(GetProjectFullName(project), projectName, StringComparison.OrdinalIgnoreCase))
            {
                return project;
            }
        }

        return null;
    }

    private static string? FindSolutionProjectPath(DTE2 dte, string projectName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var project = FindProject(dte.Solution, projectName);
        return project is null ? null : EmptyToNull(GetProjectFullName(project));
    }

    internal static string SolutionFilePath(string? solutionDirectory, string path) =>
        Path.GetFullPath(solutionDirectory is null ? path : Path.Combine(solutionDirectory, path));

    private static string? SolutionDirectory(DTE2 dte)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var solutionPath = EmptyToNull(dte.Solution?.FullName);
        return solutionPath is null ? null : Path.GetDirectoryName(solutionPath);
    }

    private static string? TryResolveReferenceInclude(string projectPath, string reference, string referenceType,
        string? solutionDirectory, Func<string, string?> findSolutionProjectPath)
    {
        try { return ResolveReferenceInclude(projectPath, reference, referenceType, solutionDirectory, findSolutionProjectPath); }
        catch (ArgumentException) { return null; }
    }

    private static ProjectItem? FindProjectItem(ProjectItems? items, string filePath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (items is null)
        {
            return null;
        }

        foreach (ProjectItem item in items)
        {
            if (ProjectItemMatches(item, filePath))
            {
                return item;
            }

            var child = FindProjectItem(item.ProjectItems, filePath);
            if (child is not null)
            {
                return child;
            }
        }

        return null;
    }

    private static bool ProjectItemMatches(ProjectItem item, string filePath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var itemPath = GetProjectItemPath(item);
        if (itemPath is null)
        {
            return string.Equals(item.Name, filePath, StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(NormalizeItemPath(itemPath), NormalizeItemPath(filePath), StringComparison.OrdinalIgnoreCase) ||
            string.Equals(Path.GetFileName(itemPath), filePath, StringComparison.OrdinalIgnoreCase);
    }

    // Callers may use forward slashes or relative segments; Visual Studio reports full paths with backslashes.
    internal static string NormalizeItemPath(string path)
    {
        try
        {
            return Path.IsPathRooted(path) ? Path.GetFullPath(path) : path.Replace('/', '\\');
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException or PathTooLongException)
        {
            return path;
        }
    }

    private static string? GetProjectItemPath(ProjectItem item)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        try
        {
            return item.FileCount > 0 ? EmptyToNull(item.FileNames[1]) : null;
        }
        catch
        {
            return null;
        }
    }

    private static ProjectInfo ProjectInfoFromProject(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var fullName = GetProjectFullName(project);
        return new ProjectInfo(
            GetProjectName(project),
            GetProjectUniqueName(project),
            fullName,
            GetProjectKind(project),
            !string.IsNullOrWhiteSpace(fullName),
            NonEmpty(TryGetProperty(project, "Language")) ?? LanguageFromProjectFile(fullName),
            TryGetProperty(project, "OutputFileName"),
            ReadBuildProperty(project, "TargetFramework") ?? ReadBuildProperty(project, "TargetFrameworks")
                ?? NonEmpty(TryGetProperty(project, "TargetFrameworkMoniker")),
            ReadBuildProperty(project, "OutputType") ?? OutputTypeName(TryGetProperty(project, "OutputType")));
    }

    private static string? NonEmpty(string? value) => string.IsNullOrWhiteSpace(value) ? null : value;

    /// <summary>SDK-style projects leave the DTE Language property empty: name the language from the project file.</summary>
    internal static string? LanguageFromProjectFile(string? projectFile) =>
        Path.GetExtension(projectFile ?? string.Empty).ToLowerInvariant() switch
        {
            ".csproj" => "CSharp",
            ".vbproj" => "VisualBasic",
            ".fsproj" => "FSharp",
            ".vcxproj" => "C++",
            _ => null,
        };

    /// <summary>The DTE OutputType property is a prjOutputType number.</summary>
    internal static string? OutputTypeName(string? dteValue) => dteValue switch
    {
        "0" => "WinExe",
        "1" => "Exe",
        "2" => "Library",
        _ => NonEmpty(dteValue),
    };

    /// <summary>An evaluated MSBuild property, so values from Directory.Build.props and SDK defaults are included.</summary>
    private static string? ReadBuildProperty(Project project, string name)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            if (Package.GetGlobalService(typeof(Microsoft.VisualStudio.Shell.Interop.SVsSolution)) is Microsoft.VisualStudio.Shell.Interop.IVsSolution solution &&
                solution.GetProjectOfUniqueName(project.UniqueName, out var hierarchy) == Microsoft.VisualStudio.VSConstants.S_OK &&
                hierarchy is Microsoft.VisualStudio.Shell.Interop.IVsBuildPropertyStorage storage &&
                storage.GetPropertyValue(name, null, (uint)Microsoft.VisualStudio.Shell.Interop._PersistStorageType.PST_PROJECT_FILE, out var value) == Microsoft.VisualStudio.VSConstants.S_OK)
            {
                return NonEmpty(value);
            }
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ArgumentException or InvalidOperationException or NotImplementedException)
        {
        }

        return null;
    }

    private static string? GetProjectName(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            return project.Name;
        }
        catch
        {
            return null;
        }
    }

    private static string? GetProjectUniqueName(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            return project.UniqueName;
        }
        catch
        {
            return null;
        }
    }

    private static string? GetProjectFullName(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            return EmptyToNull(project.FullName);
        }
        catch
        {
            return null;
        }
    }

    private static string? GetProjectKind(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            return project.Kind;
        }
        catch
        {
            return null;
        }
    }

    private static IReadOnlyCollection<string> GetStartupProjectNames(DTE2 dte)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var startupProjects = dte.Solution?.SolutionBuild?.StartupProjects;
        if (startupProjects is null)
        {
            return [];
        }

        if (startupProjects is Array array)
        {
            return array.Cast<object>()
                .Select(item => item?.ToString())
                .Where(item => !string.IsNullOrWhiteSpace(item))
                .Select(item => item!)
                .ToArray();
        }

        var single = startupProjects.ToString();
        return string.IsNullOrWhiteSpace(single) ? [] : [single];
    }

    private static string? TryGetProperty(Project project, string propertyName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        try
        {
            return project.Properties?.Item(propertyName)?.Value?.ToString();
        }
        catch
        {
            return null;
        }
    }

    private static string? EmptyToNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value;

    private static void AddIfNotBlank(IDictionary<string, string> data, string key, string? value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            data[key] = value!;
        }
    }

    private static TestTarget ResolveTestTarget(DTE2 dte, string? requestedProjectName)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var projectName = EmptyToNull(requestedProjectName);
        if (projectName is not null)
        {
            var project = FindProject(dte.Solution, projectName)
                ?? throw new ArgumentException($"Project '{projectName}' was not found or is unsupported.");
            var projectPath = EmptyToNull(GetProjectFullName(project))
                ?? throw new InvalidOperationException($"Project '{projectName}' does not have a project file path.");

            return new TestTarget(
                projectPath,
                Path.GetDirectoryName(projectPath) ?? Environment.CurrentDirectory,
                GetProjectName(project) ?? projectName);
        }

        var solutionPath = EmptyToNull(dte.Solution?.FullName)
            ?? throw new InvalidOperationException("No solution is open in Visual Studio.");
        return new TestTarget(
            solutionPath,
            Path.GetDirectoryName(solutionPath) ?? Environment.CurrentDirectory,
            Path.GetFileName(solutionPath));
    }

    private static async Task<ProcessResult> RunProcessAsync(
        string fileName,
        string arguments,
        string workingDirectory,
        CancellationToken cancellationToken)
    {
        var start = new ProcessStartInfo
        {
            FileName = fileName,
            Arguments = arguments,
            WorkingDirectory = workingDirectory,
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        UseEnglishToolOutput(start);
        return await Task.Run(() => ToolProcess.Run(start, cancellationToken), cancellationToken);
    }

    private static EnvDTE.Process? FindLocalDebuggerProcess(DTE2 dte, int processId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        return dte.Debugger.LocalProcesses
            .Cast<EnvDTE.Process>()
#pragma warning disable VSTHRD010
            .FirstOrDefault(candidate => candidate.ProcessID == processId);
#pragma warning restore VSTHRD010
    }

    private static StringBuilder CreateTestDebugArguments(string targetPath, string filter, TestDebugRequest request)
    {
        var arguments = new StringBuilder()
            .Append("test ")
            .Append(QuoteArgument(targetPath))
            .Append(" --filter ")
            .Append(QuoteArgument(filter));

        if (request.NoBuild)
        {
            arguments.Append(" --no-build");
        }

        var configuration = EmptyToNull(request.Configuration);
        if (configuration is not null)
        {
            arguments
                .Append(" --configuration ")
                .Append(QuoteArgument(configuration));
        }

        var framework = EmptyToNull(request.Framework);
        if (framework is not null)
        {
            arguments
                .Append(" --framework ")
                .Append(QuoteArgument(framework));
        }

        return arguments;
    }

    private static void AttachDebugger(EnvDTE.Process process)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        process.Attach();
    }

    private static System.Diagnostics.Process StartDebugTestProcess(
        string fileName,
        string arguments,
        string workingDirectory)
    {
        var process = new System.Diagnostics.Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments,
                WorkingDirectory = workingDirectory,
                UseShellExecute = false,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            },
            EnableRaisingEvents = true
        };
        process.StartInfo.EnvironmentVariables["VSTEST_HOST_DEBUG"] = "1";
        UseEnglishToolOutput(process.StartInfo);
        try
        {
            process.Start();
            process.StandardInput.Close();
            _ = process.Handle;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            return process;
        }
        catch
        {
            TryKill(process);
            process.Dispose();
            throw;
        }
    }

    private static string? SafeProcessName(System.Diagnostics.Process process)
    {
        try
        {
            return process.ProcessName;
        }
        catch (InvalidOperationException)
        {
            return null;
        }
    }

    private static async Task<System.Diagnostics.Process?> FindDebugTestHostAsync(
        System.Diagnostics.Process runner,
        TimeSpan timeout,
        CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (runner.HasExited) return null;
            var matches = TestHostOwnership.FindOwnedHosts(TestHostOwnership.Capture(), runner.Id, runner.StartTime.ToUniversalTime());
            if (matches.Count > 1)
                throw new InvalidOperationException("Multiple owned testhosts are waiting. Specify one project and framework; automatic attach is ambiguous.");
            if (matches.Count == 1)
            {
                return TestHostOwnership.OpenVerified(matches[0]);
            }

            await Task.Delay(500, cancellationToken).ConfigureAwait(false);
        }

        return null;
    }

    private static void CleanupDebugTestProcesses(System.Diagnostics.Process runner)
    {
        try
        {
            if (runner.HasExited) return;
            var hosts = TestHostOwnership.FindOwnedHosts(TestHostOwnership.Capture(), runner.Id, runner.StartTime.ToUniversalTime());
            foreach (var host in hosts)
            {
                try { using var process = TestHostOwnership.OpenVerified(host); TryKill(process); }
                catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or ArgumentException)
                { Trace.TraceInformation("NetVsMcp: owned testhost cleanup was unavailable: {0}", ex.Message); }
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.Management.ManagementException or System.Runtime.InteropServices.COMException or System.ComponentModel.Win32Exception or UnauthorizedAccessException or System.Security.SecurityException)
        {
            Trace.TraceInformation("NetVsMcp: testhost ownership could not be verified during cleanup: {0}", ex.Message);
        }
        finally { TryKill(runner); }
    }

    private static void TryKill(System.Diagnostics.Process process)
    {
        try
        {
            if (!process.HasExited)
            {
                process.Kill();
            }
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
        {
        }
    }

    // dotnet, MSBuild and vstest print in the Windows display language; the output parsed here
    // (the --list-tests header, the summary lines) is matched in English.
    private static void UseEnglishToolOutput(ProcessStartInfo startInfo)
    {
        startInfo.EnvironmentVariables["DOTNET_CLI_UI_LANGUAGE"] = "en";
        startInfo.EnvironmentVariables["VSLANG"] = "1033";
    }

    private static IReadOnlyCollection<TestCaseInfo> ParseListedTests(string output, string? projectName)
    {
        var tests = new List<TestCaseInfo>();
        var inList = false;
        using var reader = new StringReader(output);
        for (var line = reader.ReadLine(); line is not null; line = reader.ReadLine())
        {
            var trimmed = line.Trim();
            if (trimmed.Length == 0)
            {
                continue;
            }

            if (trimmed.StartsWith("The following Tests are available:", StringComparison.OrdinalIgnoreCase))
            {
                inList = true;
                continue;
            }

            if (!inList ||
                trimmed.StartsWith("Passed!", StringComparison.OrdinalIgnoreCase) ||
                trimmed.StartsWith("Failed!", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            tests.Add(new TestCaseInfo(trimmed, projectName, null));
        }

        return tests;
    }

    private static IReadOnlyCollection<TestResultInfo> ParseTrxResults(string resultPath)
    {
        return TrxResultReader.Read(XDocument.Load(resultPath));
    }

    private static string CreateProcessFailureMessage(string prefix, ProcessResult process)
    {
        var detail = EmptyToNull(process.StandardError) ?? EmptyToNull(process.StandardOutput);
        return detail is null
            ? $"{prefix}. Exit code: {process.ExitCode}."
            : $"{prefix}. Exit code: {process.ExitCode}. {detail.Trim()}";
    }

    private static string QuoteArgument(string value)
    {
        return "\"" + value.Replace("\"", "\\\"") + "\"";
    }

    private sealed class TestTarget
    {
        public TestTarget(string path, string workingDirectory, string displayName)
        {
            Path = path;
            WorkingDirectory = workingDirectory;
            DisplayName = displayName;
            ProjectName = System.IO.Path.GetExtension(path).Equals(".sln", StringComparison.OrdinalIgnoreCase) ||
                System.IO.Path.GetExtension(path).Equals(".slnx", StringComparison.OrdinalIgnoreCase)
                    ? null
                    : displayName;
        }

        public string Path { get; }
        public string WorkingDirectory { get; }
        public string DisplayName { get; }
        public string? ProjectName { get; }
    }
}
