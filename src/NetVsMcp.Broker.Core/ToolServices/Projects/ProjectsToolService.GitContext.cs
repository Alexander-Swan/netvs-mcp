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
    [Description("Returns best-effort git status under the routed solution root: rootPath is the repository root, branch is absent when detached, changedFiles are relative to rootPath.")]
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


    internal static async Task<GitContextResult> ReadGitContextAsync(
        string searchRoot,
        int maxFiles,
        CancellationToken cancellationToken)
    {
        try
        {
            var top = await RunGitAsync(searchRoot, "rev-parse --show-toplevel", cancellationToken);
            if (top.Failure is { } topFailure)
                return new GitContextResult(false, topFailure, searchRoot, []);
            var repositoryRoot = top.Output.Trim().Replace('/', Path.DirectorySeparatorChar);

            // Porcelain paths are relative to the repository root and, with -z, verbatim: no quoting or escapes.
            var status = await RunGitAsync(searchRoot, "status --porcelain=v1 -z --branch --untracked-files=all -- .", cancellationToken);
            if (status.Failure is { } statusFailure)
                return new GitContextResult(false, statusFailure, repositoryRoot, []);

            var (branch, files) = ParseStatus(status.Output);
            return new GitContextResult(true, "git status completed.", repositoryRoot, files.Take(maxFiles).ToArray(), branch, files.Count > maxFiles);
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
        {
            return new GitContextResult(false, ex.Message, searchRoot, []);
        }
    }

    /// <summary>Parses <c>git status --porcelain=v1 -z --branch</c>: NUL-separated records, the first
    /// "## branch...upstream", then "XY path"; a rename or copy record is followed by a record holding its old path.</summary>
    internal static (string? Branch, IReadOnlyList<string> Files) ParseStatus(string output)
    {
        string? branch = null;
        var files = new List<string>();
        var records = output.Split('\0');
        for (var i = 0; i < records.Length; i++)
        {
            var record = records[i];
            if (record.StartsWith("## ", StringComparison.Ordinal))
            {
                var head = record[3..];
                const string unborn = "No commits yet on ";
                if (head.StartsWith(unborn, StringComparison.Ordinal)) head = head[unborn.Length..];
                var end = head.IndexOf("...", StringComparison.Ordinal);
                head = (end >= 0 ? head[..end] : head.Split(' ')[0]).Trim();
                branch = head.Length == 0 || head == "HEAD" ? null : head;  // "## HEAD (no branch)" is detached
                continue;
            }

            if (record.Length < 4 || record[2] != ' ')
                continue;
            files.Add(record[3..]);
            if (record[0] is 'R' or 'C' || record[1] is 'R' or 'C')
                i++;  // the next record is the rename's source path
        }

        return (branch, files);
    }

    private static async Task<(string Output, string? Failure)> RunGitAsync(string workingFolder, string arguments, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = "-C " + ProcessArguments.Quote(workingFolder) + " " + arguments,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = System.Text.Encoding.UTF8,
                StandardErrorEncoding = System.Text.Encoding.UTF8,
                CreateNoWindow = true
            }
        };

        if (!process.Start())
            return (string.Empty, "Unable to start git.");

        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        deadline.CancelAfter(TimeSpan.FromSeconds(5));
        var outputTask = process.StandardOutput.ReadToEndAsync(deadline.Token);
        var errorTask = process.StandardError.ReadToEndAsync(deadline.Token);
        try
        {
            await Task.WhenAll(outputTask, errorTask, process.WaitForExitAsync(deadline.Token)).WaitAsync(deadline.Token);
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
            return (string.Empty, "git timed out.");
        }

        var output = await outputTask;
        var error = await errorTask;
        return process.ExitCode == 0 ? (output, null) : (output, string.IsNullOrWhiteSpace(error) ? "git failed." : error.Trim());
    }

}
