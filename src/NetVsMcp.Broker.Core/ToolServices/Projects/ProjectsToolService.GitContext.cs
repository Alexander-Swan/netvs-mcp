using System.ComponentModel;
using System.Diagnostics;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts.Projects;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Core.ToolServices.Projects;

[McpServerToolType]
internal sealed partial class ProjectsToolService : BrokerToolServiceBase
{
    private readonly BrokerToolService _tools;
    internal ProjectsToolService(BrokerToolService tools, BrokerRuntime runtime, IInspectionResponseFormatter formatter, DialogAutomationCoordinator dialogs)
        : base(runtime, formatter, dialogs) => _tools = tools;
    [BrokerToolMetadata(BrokerToolCategory.Read, requiresVisualStudioSession: true)]
    [McpServerTool(Name = "git_context", Title = "Get Git Context", ReadOnly = true, Destructive = false, Idempotent = true, OpenWorld = false)]
    [Description("Returns best-effort git status for the routed solution root.")]
    public Task<ToolResponse<GitContextResult>> GitContext(
        string? rootPath = null,
        int maxFiles = 100,
        string? sessionId = null,
        string? solutionName = null,
        string? solutionPath = null,
        CancellationToken cancellationToken = default)
    {
        if (maxFiles < 1)
        {
            return Task.FromResult(ToolResponse<GitContextResult>.Fail("Max files must be greater than zero."));
        }

        return DispatchValueAsync(
            sessionId,
            solutionName,
            solutionPath,
            async (connection, ct) =>
            {
                var solution = await connection.SolutionInfoAsync(ct);
                var searchRoot = ResolveSearchRoot(rootPath, solution);
                return await ReadGitContextAsync(searchRoot, maxFiles, ct);
            },
            cancellationToken,
            rootPath: GetRoutableWorkspacePath(rootPath));
    }


    private static async Task<GitContextResult> ReadGitContextAsync(
        string rootPath,
        int maxFiles,
        CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            using var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = "-C " + ProcessArguments.Quote(rootPath) + " status --short",
                    UseShellExecute = false,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true
                }
            };

            if (!process.Start())
            {
                return new GitContextResult(false, "Unable to start git.", rootPath, []);
            }

            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            deadline.CancelAfter(TimeSpan.FromSeconds(5));
            var outputTask = process.StandardOutput.ReadToEndAsync(deadline.Token);
            var errorTask = process.StandardError.ReadToEndAsync(deadline.Token);
            try
            {
                await Task.WhenAll(outputTask, errorTask, process.WaitForExitAsync(deadline.Token))
                    .WaitAsync(deadline.Token);
            }
            catch (OperationCanceledException) when (deadline.IsCancellationRequested)
            {
                try
                {
#if NET472
                    process.Kill();
#else
                    process.Kill(entireProcessTree: true);
#endif
                }
                catch (InvalidOperationException)
                {
                }

                cancellationToken.ThrowIfCancellationRequested();
                return new GitContextResult(false, "git status timed out.", rootPath, []);
            }

            var output = await outputTask;
            var error = await errorTask;
            if (process.ExitCode != 0)
            {
                return new GitContextResult(false, string.IsNullOrWhiteSpace(error) ? "git status failed." : error.Trim(), rootPath, []);
            }

            var changedFiles = output.Split('\n', StringSplitOptions.RemoveEmptyEntries)
                .Select(line => line.Length > 3 ? line[3..].Trim() : line.Trim())
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Take(maxFiles)
                .ToArray();

            return new GitContextResult(true, "git status completed.", rootPath, changedFiles);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return new GitContextResult(false, ex.Message, rootPath, []);
        }
    }

}
