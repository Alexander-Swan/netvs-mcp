using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

/// <summary>
/// The Visual Studio processes the tool under test started for a case. A case that fails, also in the launch itself,
/// leaves them open; cleanup asks them to close and never kills them.
/// </summary>
internal sealed partial class LaunchedInstances(DateTime runStartedUtc)
{
    private readonly List<ProcessIdentity> _launched = [];

    public ProcessIdentity[] Running => [.. _launched.Where(ProcessFacts.IsRunning)];

    /// <summary>Remembers the process a launch reply names. A launch that timed out names it too.</summary>
    public void Note(string reply)
    {
        if (LaunchedProcess().Match(reply) is not { Success: true } match)
        {
            return;
        }

        // A reply can only have started a process that is younger than the run; no other is ever closed.
        if (ProcessFacts.Find(long.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)) is { } process
            && process.StartTimeUtc >= runStartedUtc)
        {
            _launched.Add(process);
        }
    }

    /// <summary>
    /// Closes what is still open. Returns what was done, and whether Visual Studio's own sign-in prompt held an
    /// instance.
    /// </summary>
    public async Task<(IReadOnlyList<string> Notes, bool SignInPrompt)> CloseAsync(
        Func<string, Task> answerDialogs,
        TimeSpan timeout)
    {
        var notes = new List<string>();
        var prompted = false;

        foreach (var instance in Running)
        {
            var closed = await Wait.UntilAsync(async () =>
            {
                if (!ProcessFacts.IsRunning(instance))
                {
                    return true;
                }

                if (DismissSignInPrompt(instance.Id))
                {
                    prompted = true;
                }

                await answerDialogs($"vs-{instance.Id}");
                AskToClose(instance);

                return !ProcessFacts.IsRunning(instance);
            }, timeout, TimeSpan.FromSeconds(3));

            if (!closed)
            {
                throw new InvalidOperationException($"The launched Visual Studio {instance.Id} did not close; it was "
                    + "not killed.");
            }

            notes.Add($"closed the launched Visual Studio {instance.Id}");
        }

        _launched.Clear();

        if (prompted)
        {
            notes.Add("dismissed the sign-in prompt of Visual Studio");
        }

        return (notes, prompted);
    }

    private static void AskToClose(ProcessIdentity instance)
    {
        try
        {
            using var process = Process.GetProcessById(instance.Id);

            if (ProcessFacts.IsRunning(instance))
            {
                process.CloseMainWindow();
            }
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            // It ended in between.
        }
    }

    /// <summary>
    /// Presses Close on the prompt. It is recognized by its elements, since its title is translated. Nothing is signed
    /// in.
    /// </summary>
    private static bool DismissSignInPrompt(int pid)
    {
        foreach (var window in NativeWindows.Of(pid).Where(candidate => candidate.Visible))
        {
            try
            {
                var root = AutomationElement.FromHandle(window.Handle);

                if (ById(root, "SignInTitle") is null || ById(root, "LicenseType") is null)
                {
                    continue;
                }

                if (ById(root, "Button_12")?.GetCurrentPattern(InvokePattern.Pattern) is not InvokePattern close)
                {
                    continue;
                }

                close.Invoke();

                return true;
            }
            catch (Exception exception)
                when (exception is ElementNotAvailableException
                    or ElementNotEnabledException
                    or InvalidOperationException
                    or System.Runtime.InteropServices.COMException)
            {
                // The window went away or is not ready; the next round looks again.
            }
        }

        return false;
    }

    private static AutomationElement? ById(AutomationElement root, string id) =>
        root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.AutomationIdProperty, id));

    [GeneratedRegex(@"(?:""processId""\s*:\s*|\bvs-)(\d+)")]
    private static partial Regex LaunchedProcess();
}
