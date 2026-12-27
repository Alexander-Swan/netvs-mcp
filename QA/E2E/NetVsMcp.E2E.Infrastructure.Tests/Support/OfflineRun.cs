namespace NetVsMcp.E2E.Infrastructure.Tests.Support;

/// <summary>
/// Base of tests that need a whole run: a real fixture copy, and <see cref="FakeVisualStudio"/> in place of the real
/// one.
/// </summary>
public abstract class OfflineRun : IAsyncLifetime
{
    private readonly string _folder =
        Path.Combine(Path.GetTempPath(), "netvs-e2e-offline-" + Guid.NewGuid().ToString("N")[..8]);
    private MachineLock? _lock;

    internal FakeVisualStudio Studio { get; } = new();
    internal LiveRun Run { get; private set; } = null!;
    internal List<object?> Ledger => RecordFile.Read(Run.Evidence.PathOf(CaseLedger.FileName));

    public async ValueTask InitializeAsync()
    {
        var fixtures = Path.Combine(RunSettings.Repository, @"QA\fixtures");
        Assert.SkipUnless(Directory.Exists(fixtures), "The QA folder is local and not in this checkout.");
        Directory.CreateDirectory(_folder);
        _lock = MachineLock.Acquire(Path.Combine(_folder, "lock"));

        var settings = new RunSettings
        {
            RootSuffix = "OfflineQa",
            IdePath = Environment.ProcessPath!,
            VsixPath = "",
            InstalledDllPath = "",
            Endpoint = Studio.Endpoint,
            Lcid = 1033,
            Visible = false,
            BrowserPath = null,
            RunsDirectory = _folder,
            FixtureSource = fixtures,
        };

        Studio.Answer("solution_info", _ => (true, Json.Write(new { path = Run.Files.MainSolution })));

        Studio.Answer(
            "vs_list_sessions",
            _ =>
                (true, Json.Write(
                    new[]
                    {
                        new
                        {
                            sessionId = Run.Main.SessionId,
                            processId = Run.Main.Identity.Id,
                            solution = Run.Files.MainSolution
                        },
                    })));

        Prepare();

        Run = await LiveRun.CreateOfflineAsync(
            settings,
            _lock,
            run => VisualStudioInstance.Of(Process.GetCurrentProcess(), run.Files.MainSolution));
    }

    public async ValueTask DisposeAsync()
    {
        GC.SuppressFinalize(this);

        if (Run is not null)
        {
            await Run.Client.Connection.DisposeAsync();
        }

        await Studio.DisposeAsync();
        _lock?.Dispose();

        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    /// <summary>Tools a test adds have to be there before the run reads the inventory.</summary>
    protected virtual void Prepare()
    {
    }

    /// <summary>Runs a case and returns its failure, or null when it passed.</summary>
    private protected async Task<string?> RunCaseAsync(
        Func<TestCase, Task> steps,
        Type? check = null,
        string id = "S99-001",
        Fixture fixture = Fixture.Console)
    {
        try
        {
            await new CaseRunner(Run).RunAsync(
                new QaCaseAttribute(id, "offline", Priority.P1, fixture) { VerifiedBy = check },
                steps);

            return null;
        }
        catch (Exception exception) when (exception is CaseFailedException or BlockedException)
        {
            return exception.Message;
        }
    }
}
