using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S09_Packages;

/// <summary>A restore that has to start the worker processes of MSBuild itself.</summary>
public sealed class ColdRestoreTests(RunFixture fixture) : QaSuite(fixture)
{
    private static readonly TimeSpan Limit = TimeSpan.FromSeconds(45);

    /// <summary>
    /// The workers live on for the next build and hold the output of the restore open. Their low priority keeps them
    /// apart from workers that already run, so the restore is always a cold one.
    /// </summary>
    [QaCase("S09-C003", "Restore: ends although its worker processes live on", Priority.P0, Fixture.Full,
        Tools = "package_restore")]
    public Task EndsAlthoughItsWorkersLiveOn() => Contract(async test =>
    {
        var options = test.Run.Files.PathOf("Directory.Build.rsp");
        var before = LowPriorityWorkers();
        await File.WriteAllTextAsync(options, "-lowPriority");

        try
        {
            var restore = test.Client.CallAsync(new PackageRestore());
            var ended = await Task.WhenAny(restore, Task.Delay(Limit)) == restore;
            var workers = LowPriorityWorkers().Except(before).ToArray();

            Stop(workers);
            var reply = await restore;

            test.Check(workers.Length > 0, "The restore started worker processes of its own.");
            test.Check(ended, $"package_restore did not return within {Limit.TotalSeconds} s, only once its workers "
                + "were stopped.");
            test.Check(reply.Succeeded, $"The restore works: {reply.Short()}");
        }
        finally
        {
            File.Delete(options);
            Stop(LowPriorityWorkers().Except(before));
        }
    });

    private static ProcessIdentity[] LowPriorityWorkers() =>
        [.. ProcessFacts.Named("MSBuild", "dotnet").Where(worker => HasLowPriority(worker.Id))];

    private static bool HasLowPriority(int id)
    {
        try
        {
            using var process = Process.GetProcessById(id);

            return process.PriorityClass == ProcessPriorityClass.BelowNormal;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException
            or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    private static void Stop(IEnumerable<ProcessIdentity> workers)
    {
        foreach (var worker in workers.Where(ProcessFacts.IsRunning))
        {
            using var process = Process.GetProcessById(worker.Id);
            process.Kill();
        }
    }
}
