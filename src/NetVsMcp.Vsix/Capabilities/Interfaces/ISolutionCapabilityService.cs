using System.Threading;
using System.Threading.Tasks;
using NugetListRequest = NetVsMcp.Vsix.Capabilities.Projects.NugetListRequest;
using NugetListResult = NetVsMcp.Vsix.Capabilities.Projects.NugetListResult;
using NugetMutationResult = NetVsMcp.Vsix.Capabilities.Projects.NugetMutationResult;
using NugetPackageMutationRequest = NetVsMcp.Vsix.Capabilities.Projects.NugetPackageMutationRequest;
using NugetSearchRequest = NetVsMcp.Vsix.Capabilities.Projects.NugetSearchRequest;
using NugetSearchResult = NetVsMcp.Vsix.Capabilities.Projects.NugetSearchResult;
using PackageRestoreRequest = NetVsMcp.Vsix.Capabilities.Projects.PackageRestoreRequest;
using PackageRestoreResult = NetVsMcp.Vsix.Capabilities.Projects.PackageRestoreResult;
using ProjectFileRequest = NetVsMcp.Vsix.Capabilities.Projects.ProjectFileRequest;
using ProjectFileResult = NetVsMcp.Vsix.Capabilities.Projects.ProjectFileResult;
using ProjectInfo = NetVsMcp.Vsix.Capabilities.Projects.ProjectInfo;
using ProjectInfoRequest = NetVsMcp.Vsix.Capabilities.Projects.ProjectInfoRequest;
using ProjectListResult = NetVsMcp.Vsix.Capabilities.Projects.ProjectListResult;
using ProjectReferenceRequest = NetVsMcp.Vsix.Capabilities.Projects.ProjectReferenceRequest;
using ProjectReferenceResult = NetVsMcp.Vsix.Capabilities.Projects.ProjectReferenceResult;
using SolutionAddProjectRequest = NetVsMcp.Vsix.Capabilities.Projects.SolutionAddProjectRequest;
using SolutionInfoResult = NetVsMcp.Vsix.Capabilities.Projects.SolutionInfoResult;
using SolutionOpenRequest = NetVsMcp.Vsix.Capabilities.Projects.SolutionOpenRequest;
using StartupProjectResult = NetVsMcp.Vsix.Capabilities.Projects.StartupProjectResult;
using StartupProjectSetRequest = NetVsMcp.Vsix.Capabilities.Projects.StartupProjectSetRequest;
using TestDebugRequest = NetVsMcp.Vsix.Capabilities.Projects.TestDebugRequest;
using TestDebugResult = NetVsMcp.Vsix.Capabilities.Projects.TestDebugResult;
using TestDiscoverRequest = NetVsMcp.Vsix.Capabilities.Projects.TestDiscoverRequest;
using TestOperationResult = NetVsMcp.Vsix.Capabilities.Projects.TestOperationResult;
using TestResultsRequest = NetVsMcp.Vsix.Capabilities.Projects.TestResultsRequest;
using TestRunRequest = NetVsMcp.Vsix.Capabilities.Projects.TestRunRequest;

namespace NetVsMcp.Vsix.Capabilities.Interfaces;

internal interface ISolutionCapabilityService
{
    Task<SolutionInfoResult> GetSolutionInfoAsync(CancellationToken cancellationToken);
    Task<SolutionInfoResult> OpenSolutionAsync(SolutionOpenRequest request, CancellationToken cancellationToken);
    Task<SolutionInfoResult> CloseSolutionAsync(CancellationToken cancellationToken);
    Task<ProjectListResult> ListProjectsAsync(CancellationToken cancellationToken);
    Task<ProjectInfo> AddProjectAsync(SolutionAddProjectRequest request, CancellationToken cancellationToken);
    Task<ProjectInfo> RemoveProjectAsync(ProjectInfoRequest request, CancellationToken cancellationToken);
    Task<ProjectInfo?> GetProjectInfoAsync(ProjectInfoRequest request, CancellationToken cancellationToken);
    Task<ProjectInfo> AddFileAsync(ProjectFileRequest request, CancellationToken cancellationToken);
    Task<ProjectFileResult> RemoveFileAsync(ProjectFileRequest request, CancellationToken cancellationToken);
    Task<ProjectReferenceResult> AddReferenceAsync(ProjectReferenceRequest request, CancellationToken cancellationToken);
    Task<ProjectReferenceResult> RemoveReferenceAsync(ProjectReferenceRequest request, CancellationToken cancellationToken);
    Task<NugetListResult> ListNugetPackagesAsync(NugetListRequest request, CancellationToken cancellationToken);
    Task<NugetSearchResult> SearchNugetPackagesAsync(NugetSearchRequest request, CancellationToken cancellationToken);
    Task<NugetMutationResult> InstallNugetPackageAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken);
    Task<NugetMutationResult> UpdateNugetPackageAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken);
    Task<NugetMutationResult> UninstallNugetPackageAsync(NugetPackageMutationRequest request, CancellationToken cancellationToken);
    Task<StartupProjectResult> GetStartupProjectAsync(CancellationToken cancellationToken);
    Task<StartupProjectResult> SetStartupProjectAsync(StartupProjectSetRequest request, CancellationToken cancellationToken);
    Task<TestOperationResult> DiscoverTestsAsync(TestDiscoverRequest request, CancellationToken cancellationToken);
    Task<TestOperationResult> RunTestsAsync(TestRunRequest request, CancellationToken cancellationToken);
    Task<TestDebugResult> DebugTestAsync(TestDebugRequest request, CancellationToken cancellationToken);
    Task<TestOperationResult> GetTestResultsAsync(TestResultsRequest request, CancellationToken cancellationToken);
    Task<NetVsMcp.Contracts.Testing.TestResultPage> GetTestResultPageAsync(NetVsMcp.Contracts.Testing.TestResultsPageRequest request, CancellationToken cancellationToken);
    Task<PackageRestoreResult> RestorePackagesAsync(PackageRestoreRequest request, CancellationToken cancellationToken);
}
