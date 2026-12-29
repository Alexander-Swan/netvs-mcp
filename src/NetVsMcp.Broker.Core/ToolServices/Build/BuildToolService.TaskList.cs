using System.ComponentModel;
using ModelContextProtocol.Server;
using NetVsMcp.Contracts.Build;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Build;

internal sealed partial class BuildToolService : BrokerToolServiceBase
{
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "task_list_get", Title = "Get Task List Items", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns an array of Task List items (TODO/HACK/UNDONE comment tasks and user tasks) from the routed VS session.")]
    public Task<ToolResponse<TaskListResult>> TaskListGet(
        bool includeCommentTasks = true,
        bool includeUserTasks = true,
        int maxItems = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (maxItems < 1)
        {
            return Task.FromResult(ToolResponse<TaskListResult>.Fail("Max items must be greater than zero."));
        }

        var request = new TaskListRequest
        {
            IncludeCommentTasks = includeCommentTasks,
            IncludeUserTasks = includeUserTasks,
            MaxItems = maxItems
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.TaskListGetAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "task_list_add", Title = "Task List Add", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Adds a user task to the Task List through the routed VS session. Returns \"added\". Call task_list_get after adding it to obtain its live 1-based index before checking or removing it.")]
    public Task<ToolResponse<TaskListMutationResult>> TaskListAdd(
        [Description("The task description text.")]
        string description,
        [Description("Priority: High, Medium, or Low.")]
        string priority = "Medium",
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(description))
        {
            return Task.FromResult(ToolResponse<TaskListMutationResult>.Fail("Description is required."));
        }

        var request = new TaskListAddRequest
        {
            Description = description.Trim(),
            Priority = priority
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.TaskListAddAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "task_list_remove", Title = "Task List Remove", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Removes a user task created with task_list_add. Use its live 1-based task_list_get index; never assume 0. Comment tasks cannot be removed. Returns \"removed\".")]
    public Task<ToolResponse<TaskListMutationResult>> TaskListRemove(
        [Description("The 1-based index of the task item, as returned by task_list_get.")]
        int index,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var request = new TaskListMutationRequest { Index = index };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.TaskListRemoveAsync(request, ct),
            cancellationToken);
    }

    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "task_list_set_checked", Title = "Task List Set Checked", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Checks/unchecks a user task created with task_list_add. Use its live 1-based task_list_get index; never assume 0. Comment tasks cannot be checked. Returns \"updated\".")]
    public Task<ToolResponse<TaskListMutationResult>> TaskListSetChecked(
        [Description("The 1-based index of the task item, as returned by task_list_get.")]
        int index,
        bool @checked,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        var request = new TaskListSetCheckedRequest { Index = index, Checked = @checked };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.TaskListSetCheckedAsync(request, ct),
            cancellationToken);
    }

}
