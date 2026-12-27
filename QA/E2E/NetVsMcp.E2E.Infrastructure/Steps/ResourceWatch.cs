namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>Samples private memory and handles of a process once a second.</summary>
internal sealed class ResourceWatch : IAsyncDisposable
{
    private readonly Process _process;
    private readonly CancellationTokenSource _done = new();
    private readonly Task _sampling;
    private readonly Sample _before;
    private Sample _after;
    private Sample _peak;

    public ResourceWatch(int processId)
    {
        _process = Process.GetProcessById(processId);
        _before = _after = _peak = Read();
        _sampling = Task.Run(SampleAsync);
    }

    private sealed record Sample(long Memory, long Handles);

    /// <summary>In MiB, from the start to the highest sample.</summary>
    public double PeakGrowth
    {
        get
        {
            Take();

            return MebiBytes(_peak.Memory - _before.Memory);
        }
    }

    /// <summary>Takes the last sample and stops.</summary>
    public async ValueTask DisposeAsync()
    {
        await _done.CancelAsync();
        await _sampling;
        Take();
        _process.Dispose();
        _done.Dispose();
    }

    public object ToRecord() => new
    {
        memoryMiB = new
        {
            before = MebiBytes(_before.Memory),
            after = MebiBytes(_after.Memory),
            peak = MebiBytes(_peak.Memory),
        },
        handles = new { before = _before.Handles, after = _after.Handles, peak = _peak.Handles },
    };

    private async Task SampleAsync()
    {
        while (!_done.IsCancellationRequested)
        {
            Take();
            await Task.Delay(TimeSpan.FromSeconds(1), _done.Token)
                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }

    private void Take()
    {
        lock (_process)
        {
            try
            {
                _after = Read();
            }
            catch (InvalidOperationException)
            {
                // The process has ended; the last sample stays.
                return;
            }

            _peak = new Sample(Math.Max(_peak.Memory, _after.Memory), Math.Max(_peak.Handles, _after.Handles));
        }
    }

    private Sample Read()
    {
        _process.Refresh();

        return new Sample(_process.PrivateMemorySize64, _process.HandleCount);
    }

    private static double MebiBytes(long bytes) => Math.Round(bytes / 1048576.0, 1);
}
