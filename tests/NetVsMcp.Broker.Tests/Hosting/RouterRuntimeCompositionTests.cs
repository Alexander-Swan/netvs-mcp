using Microsoft.Extensions.DependencyInjection;
using NetVsMcp.Broker.Analytics;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Broker.Tests.Hosting;

public sealed class RouterRuntimeCompositionTests
{
    [Fact]
    public void RouterCompositionResolvesAnalyticsWithDefaultDatabasePath()
    {
        var services = new ServiceCollection();
        services.AddNetVsMcpBrokerCore(BrokerOptions.LocalDefault);
        services.AddNetVsMcpBrokerAnalytics(provider => provider.GetRequiredService<BrokerOptions>().AnalyticsDatabaseFilePath);

        using var provider = services.BuildServiceProvider();
        var options = provider.GetRequiredService<BrokerOptions>();
        var analytics = provider.GetRequiredService<IToolUsageAnalyticsService>();

        Assert.Equal(options.AnalyticsDatabaseFilePath, analytics.DatabasePath);
        Assert.False(string.IsNullOrWhiteSpace(analytics.DatabasePath));
    }
}
