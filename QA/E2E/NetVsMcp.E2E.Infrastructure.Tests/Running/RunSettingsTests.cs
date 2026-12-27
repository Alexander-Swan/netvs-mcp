namespace NetVsMcp.E2E.Infrastructure.Tests.Running;

/// <summary>The settings of a run: defaults, the two builds, languages and what is refused.</summary>
public sealed class RunSettingsTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("netvs-e2e-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    private RunSettings Load(
        string? suffix = "CodexQaFix",
        string? endpoint = null,
        string? configuration = null)
    {
        var file = Path.Combine(_folder, "file");
        File.WriteAllText(file, "");

        var variables = new Dictionary<string, string?>
        {
            ["NETVSMCP_E2E_ROOT_SUFFIX"] = suffix,
            ["NETVSMCP_E2E_ENDPOINT"] = endpoint,
            [RunSettings.ConfigurationVariable] = configuration,
            ["NETVSMCP_E2E_VSIX"] = file,
            ["NETVSMCP_E2E_BROWSER"] = file,
        };

        return RunSettings.Load(name => variables.GetValueOrDefault(name), _ => file, () => file);
    }

    [Fact]
    public void SettingsHaveDefaults()
    {
        var settings = Load();
        Assert.Equal("http://127.0.0.1:5051/mcp-wu", settings.WebEndpoint.AbsoluteUri);
        Assert.Equal(1033, settings.Lcid);
        Assert.True(settings.Visible);
    }

    [Theory]
    [InlineData(null, 5051, "netvs-mcp-debug-S-", @"NetVsMcp\Debug\Analytics\analytics.db")]
    [InlineData("Debug", 5051, "netvs-mcp-debug-S-", @"NetVsMcp\Debug\Analytics\analytics.db")]
    [InlineData("Release", 5050, "netvs-mcp-S-", @"Local\NetVsMcp\Analytics\analytics.db")]
    public void ABuildHasItsOwnPortPipeAndDatabase(string? configuration, int port, string pipe, string database)
    {
        var settings = Load(configuration: configuration);

        Assert.Equal(port, settings.Endpoint.Port);
        Assert.StartsWith(pipe, settings.PipeName);
        Assert.EndsWith(database, settings.AnalyticsDatabase);
    }

    [Fact]
    public void AnUnknownBuildIsRefused() =>
        Assert.Throws<BlockedException>(() => Load(configuration: "release"));

    /// <summary>The user's own instances share the router with a Release build, but not with a Debug build.</summary>
    [Fact]
    public void AReleaseBuildIsNotTestedNextToTheUsersOwnInstances()
    {
        var release = Load(configuration: "Release");
        var debug = Load();
        string[] both = [release.PipeName, debug.PipeName];

        Assert.Throws<BlockedException>(() => release.RequireNoOtherRouter(both));
        release.RequireNoOtherRouter([debug.PipeName]);
        debug.RequireNoOtherRouter(both);
    }

    [Fact]
    public void WindowNamesAreExpectedInVisualStudiosLanguage()
    {
        Assert.Equal("Output", Load().NameOf("Output"));
        Assert.Equal("Вывод", (Load() with { Lcid = 1049 }).NameOf("Output"));
        Assert.Throws<BlockedException>(() => (Load() with { Lcid = 1031 }).NameOf("Output"));
    }

    /// <summary>Breakpoint names follow Visual Studio's language, so the expected word does too.</summary>
    [Fact]
    public void BreakpointNamesAreExpectedInVisualStudiosLanguage()
    {
        Assert.Equal("line", Load().LineWord);
        Assert.Equal("строка", (Load() with { Lcid = 1049 }).LineWord);
        Assert.Matches($@"\.cs, {(Load() with { Lcid = 1031 }).LineWord} \d+", "Program.cs, Zeile 133 Zeichen 9");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("Main", null)]
    [InlineData("CodexQaFix", "http://example.com:5051/mcp")]
    [InlineData("CodexQaFix", "http://127.0.0.1:5051/")]
    [InlineData("CodexQaFix", "https://127.0.0.1:5051/mcp")]
    public void AnUnsafeHiveOrEndpointIsRefused(
        string? suffix,
        string? endpoint) => Assert.Throws<BlockedException>(() => Load(suffix, endpoint));
}
