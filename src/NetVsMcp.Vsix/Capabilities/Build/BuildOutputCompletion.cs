using System;

namespace NetVsMcp.Vsix.Capabilities.Build;

// Tells when the Build pane holds the finished output of the build that was just waited for.
// VS writes its summary after the build-done event, so the pane can still show an earlier build's
// output, including that build's summary, when the event arrives.
internal static class BuildOutputCompletion
{
    private const string SummaryFence = "==========";

    // The text the current build added: what follows the text the pane held before the build
    // started, or the whole pane when it was cleared since.
    internal static string Added(string? baseline, string current) =>
        !string.IsNullOrEmpty(baseline) && current.StartsWith(baseline, StringComparison.Ordinal)
            ? current.Substring(baseline!.Length)
            : current;

    // VS ends every build, rebuild and clean with summary lines framed by "==========" in every
    // display language ("========== Build: 1 succeeded ... =========="). Project output never
    // starts a line that way: MSBuild prefixes it with the project number ("1>").
    internal static bool HasSummary(string added)
    {
        foreach (var raw in added.Split('\n'))
        {
            var line = raw.Trim();
            if (line.Length > 2 * SummaryFence.Length &&
                line.StartsWith(SummaryFence, StringComparison.Ordinal) &&
                line.EndsWith(SummaryFence, StringComparison.Ordinal))
                return true;
        }

        return false;
    }
}
