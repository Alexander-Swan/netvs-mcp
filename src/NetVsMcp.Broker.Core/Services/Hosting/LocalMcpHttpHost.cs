using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.DependencyInjection;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Core.ToolServices;
using NetVsMcp.Contracts.Routing;

namespace NetVsMcp.Broker.Services;

internal sealed class LocalMcpHttpHost : IAsyncDisposable
{
    private static readonly JsonSerializerOptions McpToolSerializerOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        TypeInfoResolver = JsonSerializerOptions.Default.TypeInfoResolver,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly BrokerOptions _options;
    private readonly BrokerToolService _tools;
    private readonly BestPracticeGuideCatalog _bestPracticeGuides;
    private readonly IMcpResponseFormatter _responseFormatter;
    private WebApplication? _application;

    public LocalMcpHttpHost(BrokerOptions options, BrokerToolService tools, BestPracticeGuideCatalog bestPracticeGuides,
        IMcpResponseFormatter responseFormatter)
    {
        _options = options;
        _tools = tools;
        _bestPracticeGuides = bestPracticeGuides;
        _responseFormatter = responseFormatter;
    }

    public bool IsRunning => _application is not null;

    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (_application is not null)
        {
            return;
        }

        var endpoint = ParseEndpoint(_options.McpEndpoint);
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions
        {
            ApplicationName = typeof(LocalMcpHttpHost).Assembly.FullName
        });

        builder.WebHost.ConfigureKestrel(server =>
        {
            server.Listen(IPAddress.Loopback, endpoint.Port, ListenOptions);
        });

        builder.Services.Configure<JsonOptions>(json =>
        {
            json.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
            json.SerializerOptions.DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull;
            json.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
        });
        builder.Services.AddSingleton(_tools);
        builder.Services.AddSingleton(_bestPracticeGuides);
        builder.Services.AddSingleton<BestPracticeGuideSurfacer>();
        builder.Services
            .AddMcpServer()
            .WithHttpTransport(options =>
            {
                options.Stateless = true;
                options.ConfigureSessionOptions = ConfigureSessionOptionsForEndpoint;
            })
            .AddBrokerTools(_tools, McpToolSerializerOptions)
            .WithResources(new BestPracticeGuideResources(_bestPracticeGuides))
            .WithRequestFilters(filters =>
            {
                filters.AddCallToolFilter(next => async (request, cancellationToken) =>
                {
                    var result = ToolArgumentValidator.Validate(request) ?? await next(request, cancellationToken);
                    if (request.Params is { } parameters && _responseFormatter.Handles(parameters.Name))
                        _responseFormatter.Apply(result, parameters.Name,
                            _tools.GetResponseSolutionPath(parameters.Arguments), parameters.Arguments);
                    ToolFailureMarker.Apply(result);
                    request.Services
                        ?.GetService<BestPracticeGuideSurfacer>()
                        ?.AppendGuideIfFirstUse(request, result);
                    return result;
                });
            });

        var app = builder.Build();
        MapRoutes(app);

        try { await app.StartAsync(cancellationToken); }
        catch (Exception ex) when (HttpPortConflictException.IsAddressInUse(ex))
        {
            await app.DisposeAsync();
            throw new HttpPortConflictException(endpoint.Port, ex);
        }
        _application = app;
    }

    public async Task StopAsync()
    {
        if (_application is null)
        {
            return;
        }

        await _application.StopAsync();
        await _application.DisposeAsync();
        _application = null;
    }

    public async ValueTask DisposeAsync()
    {
        await StopAsync();
    }

    private void MapRoutes(WebApplication app)
    {
        app.MapGet("/", () => Results.Ok(new
        {
            name = "NetVsMcp Broker",
            transport = "MCP Streamable HTTP",
            endpoint = _options.McpEndpoint,
            mcp = "/mcp",
            mcpWebAutomation = "/mcp-wu",
            logs = "/logs",
            health = "/health"
        }));

        app.MapGet("/health", () => Results.Ok(new
        {
            status = "running",
            endpoint = _options.McpEndpoint
        }));

        app.MapGet("/logs", (int? maxFiles, int? maxCharsPerFile, string? minLevel) =>
        {
            var response = _tools.VsGetLogs(maxFiles ?? 5, maxCharsPerFile ?? 20000, minLevel);
            return response.Success
                ? Results.Ok(response.Value)
                : Results.BadRequest(response);
        });

        app.MapMcp("/mcp");
        app.MapMcp("/mcp-wu");
    }

    private Task ConfigureSessionOptionsForEndpoint(
        HttpContext httpContext,
        McpServerOptions options,
        CancellationToken cancellationToken)
    {
        var toolCollection = options.ToolCollection;
        if (toolCollection is null)
        {
            return Task.CompletedTask;
        }

        // "/mcp-wu" is the opt-in endpoint for the rarely used web/UI automation
        // tools; "/mcp" excludes them to keep the default tool list smaller.
        var isWebAutomationEndpoint = httpContext.Request.Path.StartsWithSegments("/mcp-wu");
        var profile = httpContext.Request.Query["profile"].ToString();
        if (!string.IsNullOrWhiteSpace(profile) && !ToolDiscoveryProfile.Names.Contains(profile.ToLowerInvariant()))
            throw new Microsoft.AspNetCore.Http.BadHttpRequestException("Unknown tool profile.");
        var descriptors = BrokerToolService.DiscoveryDescriptors.ToDictionary(t => t.Name, StringComparer.Ordinal);

        foreach (var tool in toolCollection.ToArray())
        {
            var isWebAutomationTool = McpEndpointRouting.IsWebAutomationTool(tool.ProtocolTool.Name);
            if (isWebAutomationTool != isWebAutomationEndpoint ||
                (!isWebAutomationEndpoint && descriptors.TryGetValue(tool.ProtocolTool.Name, out var descriptor) && !ToolDiscoveryProfile.Includes(profile, descriptor)))
            {
                toolCollection.Remove(tool);
            }
        }

        if (toolCollection.Any(tool => _responseFormatter.Handles(tool.ProtocolTool.Name)))
        {
            options.ServerInstructions =
                "Tool results use reduced JSON without success/value wrappers. " +
                "Source paths are solution-relative when possible and locations use file:line:column. " +
                "Call failures set isError and retain an error message and any recovery metadata.";
        }

        return Task.CompletedTask;
    }

    private static Uri ParseEndpoint(string endpoint)
    {
        if (!Uri.TryCreate(endpoint, UriKind.Absolute, out var uri))
        {
            throw new InvalidOperationException($"Invalid MCP endpoint '{endpoint}'.");
        }

        if (!IsLoopbackHost(uri.Host))
        {
            throw new InvalidOperationException("The broker HTTP endpoint must bind to a loopback address.");
        }

        return uri;
    }

    private static bool IsLoopbackHost(string host)
    {
        if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        return IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address);
    }

    private static void ListenOptions(ListenOptions options)
    {
        options.Protocols = HttpProtocols.Http1AndHttp2;
    }
}
