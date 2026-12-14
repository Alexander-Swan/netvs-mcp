using System.Threading;
using System.Threading.Tasks;
using BuildConfigurationInfo = NetVsMcp.Vsix.Capabilities.Build.BuildConfigurationInfo;
using BuildConfigurationSetRequest = NetVsMcp.Vsix.Capabilities.Build.BuildConfigurationSetRequest;
using BuildProjectRequest = NetVsMcp.Vsix.Capabilities.Build.BuildProjectRequest;
using BuildSolutionRequest = NetVsMcp.Vsix.Capabilities.Build.BuildSolutionRequest;
using BuildSolutionResult = NetVsMcp.Vsix.Capabilities.Build.BuildSolutionResult;
using BuildStatusInfo = NetVsMcp.Vsix.Capabilities.Build.BuildStatusInfo;
using ErrorListRequest = NetVsMcp.Vsix.Capabilities.Build.ErrorListRequest;
using ErrorListResult = NetVsMcp.Vsix.Capabilities.Build.ErrorListResult;
using OutputPaneListResult = NetVsMcp.Vsix.Capabilities.Build.OutputPaneListResult;
using OutputPaneRequest = NetVsMcp.Vsix.Capabilities.Build.OutputPaneRequest;
using OutputReadRequest = NetVsMcp.Vsix.Capabilities.Build.OutputReadRequest;
using OutputReadResult = NetVsMcp.Vsix.Capabilities.Build.OutputReadResult;
using OutputWriteRequest = NetVsMcp.Vsix.Capabilities.Build.OutputWriteRequest;
using TaskListAddRequest = NetVsMcp.Vsix.Capabilities.Build.TaskListAddRequest;
using TaskListMutationRequest = NetVsMcp.Vsix.Capabilities.Build.TaskListMutationRequest;
using TaskListMutationResult = NetVsMcp.Vsix.Capabilities.Build.TaskListMutationResult;
using TaskListRequest = NetVsMcp.Vsix.Capabilities.Build.TaskListRequest;
using TaskListResult = NetVsMcp.Vsix.Capabilities.Build.TaskListResult;
using TaskListSetCheckedRequest = NetVsMcp.Vsix.Capabilities.Build.TaskListSetCheckedRequest;

namespace NetVsMcp.Vsix.Capabilities.Interfaces;

internal interface IBuildCapabilityService
{
    Task<BuildSolutionResult> BuildSolutionAsync(BuildSolutionRequest request, CancellationToken cancellationToken);
    Task<BuildSolutionResult> BuildProjectAsync(BuildProjectRequest request, CancellationToken cancellationToken);
    Task<BuildStatusInfo> CancelBuildAsync(CancellationToken cancellationToken);
    Task<BuildSolutionResult> CleanSolutionAsync(CancellationToken cancellationToken);
    Task<BuildSolutionResult> RebuildSolutionAsync(BuildSolutionRequest request, CancellationToken cancellationToken);
    Task<BuildStatusInfo> GetBuildStatusAsync(CancellationToken cancellationToken);
    Task<BuildConfigurationInfo> GetBuildConfigurationAsync(CancellationToken cancellationToken);
    Task<BuildConfigurationInfo> SetBuildConfigurationAsync(BuildConfigurationSetRequest request, CancellationToken cancellationToken);
    Task<ErrorListResult> ListErrorsAsync(ErrorListRequest request, CancellationToken cancellationToken);
    Task<TaskListResult> ListTaskItemsAsync(TaskListRequest request, CancellationToken cancellationToken);
    Task<TaskListMutationResult> AddTaskItemAsync(TaskListAddRequest request, CancellationToken cancellationToken);
    Task<TaskListMutationResult> RemoveTaskItemAsync(TaskListMutationRequest request, CancellationToken cancellationToken);
    Task<TaskListMutationResult> SetTaskItemCheckedAsync(TaskListSetCheckedRequest request, CancellationToken cancellationToken);
    Task<OutputReadResult> ReadOutputAsync(OutputReadRequest request, CancellationToken cancellationToken);
    Task<OutputPaneListResult> ListOutputPanesAsync(CancellationToken cancellationToken);
    Task<OutputReadResult> ClearOutputAsync(OutputPaneRequest request, CancellationToken cancellationToken);
    Task<OutputReadResult> WriteOutputAsync(OutputWriteRequest request, CancellationToken cancellationToken);
}
