using NetVsMcp.Contracts;
using ModelContextProtocol.Server;
using System.ComponentModel;
using System.Diagnostics;

namespace NetVsMcp.Broker.Services;

internal sealed partial class BrokerToolService
{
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
                return ReadGitContext(searchRoot, maxFiles);
            },
            cancellationToken,
            rootPath: GetRoutableWorkspacePath(rootPath));
    }

    private static GitContextResult ReadGitContext(string rootPath, int maxFiles)
    {
        try
        {
            using var process = new Process();
            process.StartInfo = new ProcessStartInfo
            {
                FileName = "git",
                Arguments = $"-C \"{rootPath}\" status --short",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };

            if (!process.Start())
            {
                return new GitContextResult(false, "Unable to start git.", rootPath, []);
            }

            if (!process.WaitForExit(5000))
            {
                try
                {
                    process.Kill(entireProcessTree: true);
                }
                catch (InvalidOperationException)
                {
                }

                return new GitContextResult(false, "git status timed out.", rootPath, []);
            }

            var output = process.StandardOutput.ReadToEnd();
            var error = process.StandardError.ReadToEnd();
            if (process.ExitCode != 0)
            {
                return new GitContextResult(false, string.IsNullOrWhiteSpace(error) ? "git status failed." : error.Trim(), rootPath, []);
            }

            var changedFiles = output.Split([Environment.NewLine], StringSplitOptions.RemoveEmptyEntries)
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
