namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

/// <summary>
/// One live run at a time on this machine: every run uses the same port and the same desktop.
/// Windows releases the lock when the owning process ends, however it ends.
/// </summary>
internal sealed class MachineLock : IDisposable
{
    private readonly FileStream _file;

    private MachineLock(FileStream file) => _file = file;

    public static string DefaultPath => Path.Combine(Path.GetTempPath(), "NetVsMcp.E2E.lock");

    public static MachineLock Acquire(string? path = null)
    {
        try
        {
            var file = new FileStream(path ?? DefaultPath, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.Read);
            file.SetLength(0);
            file.Write(Encoding.UTF8.GetBytes($"{Environment.ProcessId}"));
            file.Flush();

            return new MachineLock(file);
        }
        catch (IOException exception)
        {
            throw new BlockedException($"Another live run is active on this machine ({exception.Message})");
        }
    }

    public void Dispose() => _file.Dispose();
}
