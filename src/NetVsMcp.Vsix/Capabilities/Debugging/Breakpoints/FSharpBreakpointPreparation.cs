using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;
using Microsoft.VisualStudio.ComponentModelHost;
using Microsoft.VisualStudio.LanguageServices;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Threading;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Breakpoints;

/// <summary>
/// Gets the F# editor ready to check a breakpoint location. Visual Studio checks the location of a new breakpoint on
/// the UI thread and blocks that thread until the F# editor answers. The first answer for a project needs the UI thread
/// as well, so Visual Studio can freeze for good. Asking the same question first, with the UI thread free, avoids that.
/// An editor asked while the solution still loads knows no source file and then refuses every line, also later.
/// </summary>
internal static class FSharpBreakpointPreparation
{
    private static readonly TimeSpan AnswerLimit = TimeSpan.FromSeconds(20);
    private static readonly TimeSpan LocationLimit = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan Pause = TimeSpan.FromMilliseconds(200);

    // Projects whose editor has found a location before. It is ready, so a line it does not accept has no code.
    private static readonly ConcurrentDictionary<ProjectId, bool> Ready = new();

    /// <summary>Called on the UI thread, and returns to it.</summary>
    public static Task PrepareAsync(string file, int line, int column, Func<CancellationToken, Task> waitForSolutionLoad,
        CancellationToken cancellationToken) =>
        IsFSharp(file) ? PrepareFSharpAsync(file, line, column, waitForSolutionLoad, cancellationToken) : Task.CompletedTask;

    private static async Task PrepareFSharpAsync(string file, int line, int column, Func<CancellationToken, Task> waitForSolutionLoad,
        CancellationToken cancellationToken)
    {
        await waitForSolutionLoad(cancellationToken);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var workspace = (Package.GetGlobalService(typeof(SComponentModel)) as IComponentModel)?.GetService<VisualStudioWorkspace>();
        if (workspace is null) return;

        ProjectId? project = null;
        await TaskScheduler.Default;
        await WaitAsync(
            async token =>
            {
                var solution = workspace.CurrentSolution;
                var document = solution.GetDocumentIdsWithFilePath(file).Select(solution.GetDocument).FirstOrDefault(d => d is not null);
                if (document is null) return false;
                project = document.Project.Id;
                return await ResolveAsync(document, line, column, token).ConfigureAwait(false);
            },
            () => project is not null && Ready.ContainsKey(project),
            AnswerLimit, LocationLimit, Pause, cancellationToken).ConfigureAwait(false);
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
    }

    internal static bool IsFSharp(string file) =>
        file.EndsWith(".fs", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".fsx", StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Asks until the location is found. Without one it stops after <paramref name="locationLimit"/>, or at once when
    /// the editor <paramref name="isReady"/>, and Visual Studio decides. An editor that does not answer at all within
    /// <paramref name="answerLimit"/> would freeze Visual Studio, so that is an error, and so is one that has lost the project.
    /// </summary>
    internal static async Task WaitAsync(Func<CancellationToken, Task<bool>> find, Func<bool> isReady, TimeSpan answerLimit,
        TimeSpan locationLimit, TimeSpan pause, CancellationToken cancellationToken)
    {
        var waited = Stopwatch.StartNew();
        while (true)
        {
            using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var answer = Task.Run(() => find(attempt.Token), attempt.Token);
            var left = answerLimit - waited.Elapsed;
            if (await Task.WhenAny(answer, Task.Delay(left > TimeSpan.Zero ? left : TimeSpan.Zero, attempt.Token)).ConfigureAwait(false) != answer)
            {
                attempt.Cancel();
                _ = answer.ContinueWith(late => _ = late.Exception, CancellationToken.None, TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);
                cancellationToken.ThrowIfCancellationRequested();
                throw new InvalidOperationException("The F# editor of Visual Studio is not ready yet, so no breakpoint was set. Try again in a few seconds.");
            }

            var (found, lost) = (false, false);
            try
            {
                found = await answer.ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (!attempt.IsCancellationRequested)
            {
                // The answer of an editor without the options of the project. It never gets them again when the solution
                // was closed too early in its load.
                lost = true;
            }

            attempt.Cancel();
            if (found || (!lost && isReady())) return;
            if (waited.Elapsed >= locationLimit)
            {
                if (!lost) return;
                throw new InvalidOperationException("The F# editor of Visual Studio has lost the options of this project, so no " +
                    "breakpoint was set. This happens when a solution is closed while it still loads. Restart Visual Studio to repair it.");
            }

            await Task.Delay(pause, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task<bool> ResolveAsync(Document document, int line, int column, CancellationToken cancellationToken)
    {
        var text = await document.GetTextAsync(cancellationToken).ConfigureAwait(false);
        if (line > text.Lines.Count) return true;
        var start = text.Lines[line - 1].Start;
        var position = Math.Min(start + Math.Max(column, 1) - 1, text.Lines[line - 1].End);

        // The service is internal to Roslyn, and it is the one Visual Studio asks.
        var contract = AppDomain.CurrentDomain.GetAssemblies()
            .FirstOrDefault(assembly => assembly.GetName().Name == "Microsoft.CodeAnalysis.Features")
            ?.GetType("Microsoft.CodeAnalysis.Debugging.IBreakpointResolutionService");
        var get = document.Project.Services.GetType().GetMethod("GetService", Type.EmptyTypes);
        var service = contract is null ? null : get?.MakeGenericMethod(contract).Invoke(document.Project.Services, null);
        if (service is null || contract!.GetMethod("ResolveBreakpointAsync")?.Invoke(service,
            [document, new TextSpan(position, 0), cancellationToken]) is not Task task)
        {
            Trace.TraceWarning("NetVsMcp cannot prepare F# breakpoints in this version of Visual Studio.");
            return true;
        }

        await task.ConfigureAwait(false);
        if (task.GetType().GetProperty("Result")?.GetValue(task) is null) return false;
        Ready[document.Project.Id] = true;
        return true;
    }
}
