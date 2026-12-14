using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NetVsMcp.Broker.Core.ToolServices;
using NetVsMcp.Broker.Core.ToolServices.Actions;
using NetVsMcp.Broker.Core.ToolServices.Automation;
using NetVsMcp.Broker.Core.ToolServices.Build;
using NetVsMcp.Broker.Core.ToolServices.Debugging;
using NetVsMcp.Broker.Core.ToolServices.Diagnostics;
using NetVsMcp.Broker.Core.ToolServices.Editing;
using NetVsMcp.Broker.Core.ToolServices.Navigation;
using NetVsMcp.Broker.Core.ToolServices.Projects;
using NetVsMcp.Broker.Core.ToolServices.Sessions;
using NetVsMcp.Broker.Core.ToolServices.Testing;

namespace NetVsMcp.Broker.Services;

public static class BrokerCoreServiceCollectionExtensions
{
    public static IServiceCollection AddNetVsMcpBrokerCore(
        this IServiceCollection services,
        string[]? args,
        SessionRegistry? sessions = null,
        Func<IServiceProvider, bool>? shutdownAllowed = null,
        Action<IServiceProvider>? requestShutdown = null)
    {
        var initial = BrokerOptions.LocalDefault.WithArgs(args);
        var settingsStore = new BrokerSettingsStore(initial.EffectiveSettingsFilePath);
        var options = BrokerOptions.LocalDefault.ApplyPersistedSettings(settingsStore.Load()).WithArgs(args);

        return services.AddNetVsMcpBrokerCore(options, sessions, shutdownAllowed, requestShutdown);
    }

    public static IServiceCollection AddNetVsMcpBrokerCore(
        this IServiceCollection services,
        BrokerOptions options,
        SessionRegistry? sessions = null,
        Func<IServiceProvider, bool>? shutdownAllowed = null,
        Action<IServiceProvider>? requestShutdown = null)
    {
        services.AddNetVsMcpBrokerServices(options, sessions, shutdownAllowed, requestShutdown);
        services.AddSingleton<BestPracticeGuideCatalog>();
        services.TryAddSingleton<IMcpResponseFormatter, CompactMcpResponseFormatter>();
        services.TryAddSingleton<IInspectionResponseFormatter, InspectionResponseFormatter>();
        services.AddSingleton(BrokerRuntime.Create);

        return services;
    }

    internal static IMcpServerBuilder AddBrokerTools(
        this IMcpServerBuilder builder, BrokerToolService tools, JsonSerializerOptions serializerOptions) =>
        builder
            .WithTools<ActionsToolService>(tools.Actions, serializerOptions)
            .WithTools<AutomationToolService>(tools.Automation, serializerOptions)
            .WithTools<BuildToolService>(tools.Build, serializerOptions)
            .WithTools<DebuggingToolService>(tools.Debugging, serializerOptions)
            .WithTools<DiagnosticsToolService>(tools.Diagnostics, serializerOptions)
            .WithTools<EditingToolService>(tools.Editing, serializerOptions)
            .WithTools<NavigationToolService>(tools.Navigation, serializerOptions)
            .WithTools<ProjectsToolService>(tools.Projects, serializerOptions)
            .WithTools<SessionsToolService>(tools.Sessions, serializerOptions)
            .WithTools<TestingToolService>(tools.Testing, serializerOptions);
}
