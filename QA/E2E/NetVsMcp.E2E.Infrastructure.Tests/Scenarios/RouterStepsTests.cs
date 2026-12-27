namespace NetVsMcp.E2E.Infrastructure.Tests.Scenarios;

/// <summary>The parts of the router cases that need no Visual Studio.</summary>
public sealed class RouterStepsTests : OfflineRun
{
    [Fact]
    public async Task ListenerIsTheProcessThatHoldsThePort()
    {
        using var listener = new System.Net.Sockets.TcpListener(System.Net.IPAddress.Loopback, 0);
        listener.Start();

        Assert.Equal(
            Environment.ProcessId,
            await RouterSteps.ListenerAsync(((System.Net.IPEndPoint)listener.LocalEndpoint).Port));

        Assert.Null(await RouterSteps.ListenerAsync(RouterSteps.FreePort()));
    }

    [Fact]
    public async Task HealthIsAnAnswerOrNothing()
    {
        Assert.Contains("running", await RouterSteps.HealthAsync(Studio.Endpoint));
        Assert.Null(await RouterSteps.HealthAsync(new Uri($"http://127.0.0.1:{RouterSteps.FreePort()}/")));
    }

    /// <summary>The tests wait for one refresh of the status bar and no longer than that needs.</summary>
    [Fact]
    public void TheStatusBarRefreshesWithinTheWait()
    {
        var source = File.ReadAllText(
            Path.Combine(RunSettings.Repository, @"src\NetVsMcp.Vsix\UI\StatusBar\RouterStatusBar.cs"));

        var interval = double.Parse(
            Regex.Match(source, @"new DispatcherTimer\(TimeSpan\.FromSeconds\((\d+)\)").Groups[1].Value,
            CultureInfo.InvariantCulture);

        Assert.InRange(RouterSteps.StatusBarRefresh.TotalSeconds, interval + 0.5, interval + 1.5);
    }

    [Fact]
    public void InterfaceLabelsExist() =>
        Assert.All(
            new[] { "StatusAutomationName", "IsMaster", "MakeMaster", "SaveSettings", "SettingsSaved", "Refresh" },
            key => Assert.NotEmpty(RouterSteps.Label(key)));

    [Fact]
    public async Task SettingsCaseStatesThatTheStartupRollbackWasNotCarriedOut()
    {
        Assert.Contains(
            "blocked",
            await RunCaseAsync(test => new RouterSteps(new ContractSteps(test)).ChangeSettings(), id: "S22-007"));

        Assert.Equal(RouterSteps.NoStartupRollback, Assert.Single(Ledger[0].Items("notCovered")));
    }
}
