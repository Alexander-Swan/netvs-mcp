namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// Starts the live run when the first live case needs it, and ends it after the last test. Self-tests never start
/// it.
/// </summary>
public sealed class RunFixture : IAsyncLifetime
{
    private Task<LiveRun>? _run;

    internal bool IsStarted => _run is { IsCompletedSuccessfully: true };

    /// <summary>A run that could not start is not tried again: every live case then reports the same reason.</summary>
    internal Task<LiveRun> RunAsync() => _run ??= LiveRun.StartAsync();

    public ValueTask InitializeAsync() => ValueTask.CompletedTask;

    public async ValueTask DisposeAsync()
    {
        if (IsStarted)
        {
            await (await _run!).DisposeAsync();
        }
    }
}
