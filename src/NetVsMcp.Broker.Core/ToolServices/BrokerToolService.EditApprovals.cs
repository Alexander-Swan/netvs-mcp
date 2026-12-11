using NetVsMcp.Contracts;
using ModelContextProtocol.Server;
using System.ComponentModel;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Services;

internal sealed partial class BrokerToolService
{
    [BrokerToolMetadata(BrokerToolCategory.EditPreview, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "edit_preview", Title = "Edit Preview", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Prepares a safe-edit preview without applying it. Required operation is write (whole buffer), insert (line/column), or replace (start/end coordinates); path and text are required for all three. Returns an editId and the affected path and range. Use that ID with edit_approve or edit_reject on the same VS session. Compact output.")]
    public Task<ToolResponse<EditPreviewResult>> EditPreview(
        [Description("Required operation: write (whole buffer), insert (line/column), or replace (start/end coordinates).")]
        string? operation = null,
        [Description("Required path argument; solution-relative or absolute file path. Prefer forward slashes.")]
        string? path = null,
        [Description("Required replacement or inserted text. Empty text is valid; omission is rejected.")]
        string? text = null,
        bool createIfMissing = false,
        bool saveAfterEdit = false,
        [Description("1-based line number; required when operation is 'insert'.")]
        int line = 0,
        [Description("1-based column number; required when operation is 'insert'.")]
        int column = 0,
        [Description("1-based start line number; required when operation is 'replace'.")]
        int startLine = 0,
        [Description("1-based start column number; required when operation is 'replace'.")]
        int startColumn = 0,
        [Description("1-based end line number; required when operation is 'replace'.")]
        int endLine = 0,
        [Description("1-based end column number; required when operation is 'replace'.")]
        int endColumn = 0,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateEditPreview(operation, path, text, line, column, startLine, startColumn, endLine, endColumn) is { } validation)
        {
            return Task.FromResult(ToolResponse<EditPreviewResult>.Fail(validation));
        }

        var normalizedOperation = operation!.Trim().ToLowerInvariant();
        var normalizedPath = path!.Trim();
        var request = new EditPreviewRequest
        {
            Operation = normalizedOperation,
            Path = normalizedPath,
            Text = text!,
            CreateIfMissing = createIfMissing,
            SaveAfterEdit = saveAfterEdit,
            Line = line,
            Column = column,
            StartLine = startLine,
            StartColumn = startColumn,
            EndLine = endLine,
            EndColumn = endColumn
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.EditPreviewAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.EditDirect, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "edit_approve", Title = "Edit Approve", ReadOnly = false, Destructive = false, Idempotent = false, OpenWorld = false)]
    [Description("Applies a staged edit after validating the current buffer. Returns true if saved or false if applied without saving. First call edit_preview and use its editId with the same session route. Compact output.")]
    public Task<ToolResponse<EditDecisionResult>> EditApprove(
        string? editId = null,
        bool saveAfterApply = false,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateEditId(editId) is { } validation)
        {
            return Task.FromResult(ToolResponse<EditDecisionResult>.Fail(validation));
        }

        var request = new EditDecisionRequest
        {
            EditId = editId!.Trim(),
            SaveAfterApply = saveAfterApply
        };

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.EditApproveAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.EditPreview, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "edit_reject", Title = "Edit Reject", ReadOnly = false, Destructive = true, Idempotent = false, OpenWorld = false)]
    [Description("Discards a staged edit and returns true. First call edit_preview and use its editId with the same session route. Compact output.")]
    public Task<ToolResponse<EditDecisionResult>> EditReject(
        string? editId = null,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (ValidateEditId(editId) is { } validation)
        {
            return Task.FromResult(ToolResponse<EditDecisionResult>.Fail(validation));
        }

        var request = new EditDecisionRequest { EditId = editId!.Trim() };
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            (connection, ct) => connection.EditRejectAsync(request, ct),
            cancellationToken);
    }
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true, CompactOutput = true)]
    [McpServerTool(Name = "edit_list_pending", Title = "Edit List Pending", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Lists staged edits by ID, operation, path, and range. Compact output.")]
    public Task<ToolResponse<PendingEditListResult>> EditListPending(
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            static (connection, ct) => connection.EditListPendingAsync(ct),
            cancellationToken);
    }
    private static string? ValidateEditPreview(
        string? operation,
        string? path,
        string? text,
        int line,
        int column,
        int startLine,
        int startColumn,
        int endLine,
        int endColumn)
    {
        if (operation is null)
        {
            return MissingRequiredParameter("operation");
        }

        if (string.IsNullOrWhiteSpace(operation))
        {
            return "Edit operation is required.";
        }

        if (ValidateRequiredPath(path) is { } pathValidation)
        {
            return pathValidation;
        }

        if (text is null)
        {
            return MissingRequiredParameter("text");
        }

        return operation.Trim().ToLowerInvariant() switch
        {
            "write" => null,
            "insert" => ValidatePosition(line, column),
            "replace" => ValidateRange(startLine, startColumn, endLine, endColumn),
            _ => "Edit operation must be one of: write, insert, replace."
        };
    }
    private static string? ValidateEditId(string? editId)
    {
        if (editId is null)
        {
            return MissingRequiredParameter("editId");
        }

        return string.IsNullOrWhiteSpace(editId)
            ? "Edit id is required."
            : null;
    }
}
