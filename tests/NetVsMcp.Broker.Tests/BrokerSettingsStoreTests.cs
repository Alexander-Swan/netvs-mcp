using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Logging;

namespace NetVsMcp.Broker.Tests;

public sealed class BrokerSettingsStoreTests
{
    [Fact]
    public void Load_ReturnsEmptySettingsWhenFileDoesNotExist()
    {
        var store = new BrokerSettingsStore(CreateTempFilePath());

        var settings = store.Load();

        Assert.Null(settings.Port);
        Assert.Null(settings.LogsDirectory);
        Assert.Null(settings.SessionsDirectory);
        Assert.Equal(BrokerLogLevel.Info, settings.MinimumLogLevel);
        Assert.False(settings.UsageAnalyticsEnabled);
        Assert.Null(settings.UsageAnalyticsRetentionDays);
        Assert.False(settings.HasOnboarded);
    }

    [Fact]
    public void Update_ThenLoad_RoundTripsIndividualFields()
    {
        var store = new BrokerSettingsStore(CreateTempFilePath());

        store.Update(s => s with { SessionsDirectory = @"C:\Sessions\netvs-mcp-test" });
        store.Update(s => s with { Port = 5099 });
        store.Update(s => s with { MinimumLogLevel = BrokerLogLevel.Warning });
        store.Update(s => s with { UsageAnalyticsEnabled = true, UsageAnalyticsRetentionDays = 30 });
        store.Update(s => s with { HasOnboarded = true });

        var loaded = store.Load();

        Assert.Equal(@"C:\Sessions\netvs-mcp-test", loaded.SessionsDirectory);
        Assert.Equal(5099, loaded.Port);
        Assert.Equal(BrokerLogLevel.Warning, loaded.MinimumLogLevel);
        Assert.True(loaded.UsageAnalyticsEnabled);
        Assert.Equal(30, loaded.UsageAnalyticsRetentionDays);
        Assert.True(loaded.HasOnboarded);
    }

    [Fact]
    public void Update_PersistsAcrossSeparateStoreInstances()
    {
        var path = CreateTempFilePath();
        new BrokerSettingsStore(path).Update(s => s with { LogsDirectory = @"C:\Logs\netvs-mcp-test" });

        var reloaded = new BrokerSettingsStore(path).Load();

        Assert.Equal(@"C:\Logs\netvs-mcp-test", reloaded.LogsDirectory);
    }

    private static string CreateTempFilePath() => Path.Combine(
        Path.GetTempPath(),
        "NetVsMcp.Broker.Tests",
        Guid.NewGuid().ToString("N"),
        "settings.json");
}
