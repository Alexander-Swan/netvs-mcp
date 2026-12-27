namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

/// <summary>
/// A process as the operating system reports it. PID and start time together identify it, since PIDs are reused.
/// </summary>
internal sealed record ProcessIdentity(int Id, string Name, DateTime StartTimeUtc);

internal static class ProcessFacts
{
    /// <summary>The running process with this PID, or null.</summary>
    public static ProcessIdentity? Find(long pid)
    {
        try
        {
            using var process = Process.GetProcessById((int)pid);

            return process.HasExited
                ? null
                : new ProcessIdentity(process.Id, process.ProcessName, process.StartTime.ToUniversalTime());
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException)
        {
            return null;
        }
    }

    public static bool IsRunning(ProcessIdentity identity) => Find(identity.Id) == identity;

    public static ProcessIdentity[] Named(params string[] names) =>
        [.. names
            .SelectMany(IdsOf)
            .Select(id => Find(id))
            .OfType<ProcessIdentity>()];

    private static int[] IdsOf(string name)
    {
        var processes = Process.GetProcessesByName(name);
        var ids = processes.Select(process => process.Id).ToArray();

        foreach (var process in processes)
        {
            process.Dispose();
        }

        return ids;
    }
}
