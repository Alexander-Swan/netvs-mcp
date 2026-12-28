using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using EnvDTE;
using Microsoft.VisualStudio.OperationProgress;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Threading;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Capabilities.Navigation;

/// <summary>
/// Visual Studio reports a solution as open before its projects are in the Roslyn workspace. A symbol lookup in between
/// finds no document, or only some of the references, and looks like a complete answer.
/// </summary>
internal static class SolutionLoadWaiter
{
    internal const string StillLoadingMessage =
        "The solution is still loading, so symbols and references are not complete yet. Try again shortly.";

    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(30);

    internal static async Task WaitAsync(AsyncPackage package, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await package.GetServiceAsync(typeof(DTE)) as DTE;
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        // Without a solution file, as for an opened folder, no solution load ever completes.
        if (!IsSolutionFile(dte?.Solution?.FullName) ||
            await package.GetServiceAsync(typeof(SVsOperationProgress)) is not IVsOperationProgressStatusService progress)
        {
            return;
        }

        var stage = progress.GetStageStatusForSolutionLoad(CommonOperationProgressStageIds.Intellisense);
        await WaitAsync(async () => await stage.WaitForCompletionAsync(), Limit, cancellationToken);
    }

    /// <summary>
    /// For a caller about to close the solution. The F# editor loses a solution that is closed early in its load, until
    /// Visual Studio restarts. A load that does not end in time does not keep the solution open.
    /// </summary>
    internal static async Task WaitBeforeCloseAsync(Func<Task> waitForLoad)
    {
        try
        {
            await waitForLoad();
        }
        catch (InvalidOperationException exception) when (exception.Message == StillLoadingMessage)
        {
            System.Diagnostics.Trace.TraceWarning("NetVsMcp closes a solution that is still loading.");
        }
    }

    internal static bool IsSolutionFile(string? path) =>
        !string.IsNullOrEmpty(path) &&
        Path.GetExtension(path).ToLowerInvariant() is ".sln" or ".slnx" or ".slnf";

    internal static async Task WaitAsync(Func<Task> waitForLoad, TimeSpan limit, CancellationToken cancellationToken)
    {
        try
        {
            await waitForLoad().WithCancellation(cancellationToken).WithTimeout(limit);
        }
        catch (TimeoutException exception)
        {
            throw new InvalidOperationException(StillLoadingMessage, exception);
        }
    }
}
