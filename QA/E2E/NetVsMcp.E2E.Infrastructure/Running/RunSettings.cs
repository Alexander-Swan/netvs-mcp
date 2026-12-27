using System.Security.Principal;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// What a live run uses. Everything comes from environment variables, which live.runsettings sets.
/// </summary>
internal sealed partial record RunSettings
{
    /// <summary>Runs the performance cases. They judge speed and resources only.</summary>
    public const string PerformanceVariable = "NETVSMCP_E2E_PERFORMANCE";

    /// <summary>Runs the long forms of functional cases: more data, more rounds, more time.</summary>
    public const string LongVariable = "NETVSMCP_E2E_LONG";

    /// <summary>A folder with earlier runs, to judge performance cases by.</summary>
    public const string BaselineVariable = "NETVSMCP_E2E_BASELINE";

    /// <summary>
    /// Leaves Visual Studio open after the run, and lets the next run use it. Performance runs always start their own.
    /// </summary>
    public const string KeepOpenVariable = "NETVSMCP_E2E_KEEP_VS";

    /// <summary>Shortens the four-hour S14-I03 for a trial, which then never counts as passed.</summary>
    public const string SoakMinutesVariable = "NETVSMCP_E2E_SOAK_MINUTES";

    /// <summary>
    /// The build under test, Debug or Release. Without it, Debug. They differ in port, pipe and usage database.
    /// </summary>
    public const string ConfigurationVariable = "NETVSMCP_E2E_CONFIGURATION";

    /// <summary>
    /// Runs S22-001 and S22-002 with the Release build in the user's normal Visual Studio profile instead of the build
    /// under test, and allows the performance cases that need that build.
    /// </summary>
    public const string ReleaseVariable = "NETVSMCP_E2E_RELEASE";

    /// <summary>The VSIX of that Release build.</summary>
    public const string ReleaseVsixVariable = "NETVSMCP_E2E_RELEASE_VSIX";

    /// <summary>The address of that Release build, when the user changed its port.</summary>
    public const string ReleaseEndpointVariable = "NETVSMCP_E2E_RELEASE_ENDPOINT";

    /// <summary>A folder with the results of an earlier S21-001, to compare with.</summary>
    public const string RouterBaselineVariable = "NETVSMCP_E2E_ROUTER_BASELINE";

    /// <summary>A folder with what a person recorded for the manual cases, see <see cref="ManualEvidence"/>.</summary>
    public const string ManualEvidenceVariable = "NETVSMCP_E2E_MANUAL_EVIDENCE";

    public required string RootSuffix { get; init; }
    public required string IdePath { get; init; }
    public required string VsixPath { get; init; }
    public required string InstalledDllPath { get; init; }
    public required Uri Endpoint { get; init; }

    /// <summary>Debug or Release.</summary>
    public string Configuration { get; init; } = "Debug";

    public bool IsRelease => Configuration == "Release";

    /// <summary>
    /// The pipe of the router. All instances of this Windows user that run the same kind of build share it, whatever
    /// their Visual Studio profile, so a Release build under test would join the user's own instances.
    /// </summary>
    public string PipeName => PipeOf(Configuration);

    /// <summary>The usage statistics. A Release build under test adds to those of the user.</summary>
    public string AnalyticsDatabase => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NetVsMcp",
        IsRelease ? "" : "Debug",
        @"Analytics\analytics.db");

    public required int Lcid { get; init; }

    /// <summary>
    /// Visual Studio names a breakpoint after its place, in its display language: "Program.cs, line 133 character 9".
    /// In a language without an entry here, any word is accepted.
    /// </summary>
    public string LineWord => Lcid switch
    {
        1033 => "line",
        1049 => "строка",
        _ => @"\p{L}+",
    };

    /// <summary>What the compiler, which speaks Visual Studio's language, says about an unknown name.</summary>
    public string UnknownName(string name) => Lcid switch
    {
        1033 => $"error CS0103: The name '{name}' does not exist in the current context",
        1049 => $"error CS0103: Имя \"{name}\" не существует в текущем контексте.",
        _ => throw new BlockedException($"The compiler's message in language {Lcid} is not known."),
    };

    /// <summary>
    /// The names Visual Studio shows for its own windows and output panes. The tools list these, and also accept the
    /// English ones.
    /// </summary>
    public string NameOf(string englishName) => (Lcid, englishName) switch
    {
        (1033, _) => englishName,
        (1049, "Build") => "Сборка",
        (1049, "Debug") => "Отладка",
        (1049, "Solution Explorer") => "Обозреватель решений",
        (1049, "Error List") => "Список ошибок",
        (1049, "Output") => "Вывод",
        _ => throw new BlockedException($"What Visual Studio calls '{englishName}' in language {Lcid} is not known."),
    };

    public required bool Visible { get; init; }
    public bool KeepOpen { get; init; }
    public required string? BrowserPath { get; init; }
    public required string RunsDirectory { get; init; }
    public required string FixtureSource { get; init; }

    /// <summary>The web and desktop automation endpoint of the same server.</summary>
    public Uri WebEndpoint => new(Endpoint.AbsoluteUri + "-wu");

    public static bool PerformanceEnabled => IsSet(PerformanceVariable);
    public static bool LongEnabled => IsSet(LongVariable);

    public static string Repository { get; } = FindRepository();

    [GeneratedRegex("(?i)^Exp$|Qa")]
    private static partial Regex IsolatedHive();

    public static RunSettings Load() => Load(Environment.GetEnvironmentVariable, FindInstalledDll, FindIde);

    internal static RunSettings Load(
        Func<string, string?> variable,
        Func<string, string> findInstalledDll,
        Func<string> findIde)
    {
        string? Read(string name) => variable("NETVSMCP_E2E_" + name) is { Length: > 0 } value ? value : null;

        var suffix =
            Read("ROOT_SUFFIX")
                ?? throw new BlockedException("Live tests need live.runsettings (dotnet test -s live.runsettings), or "
                    + "NETVSMCP_E2E_ROOT_SUFFIX set to the isolated Visual Studio hive under test.");

        if (!IsolatedHive().IsMatch(suffix))
        {
            throw new BlockedException($"'{suffix}' is not an isolated QA hive (Exp, or a name with Qa).");
        }

        var configuration = Read("CONFIGURATION") ?? "Debug";

        if (configuration is not ("Debug" or "Release"))
        {
            throw new BlockedException($"{ConfigurationVariable} must be Debug or Release, not '{configuration}'.");
        }

        var port = configuration == "Release" ? 5050 : 5051;
        var endpoint = new Uri(Read("ENDPOINT") ?? $"http://127.0.0.1:{port}/mcp");

        if (endpoint.Scheme != "http" || !endpoint.IsLoopback || endpoint.AbsolutePath != "/mcp")
        {
            throw new BlockedException($"The endpoint must be a loopback http address ending in /mcp, not {endpoint}.");
        }

        var browser = Read("BROWSER") ?? new[]
        {
            @"C:\Program Files\Google\Chrome\Application\chrome.exe",
            @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
        }.FirstOrDefault(File.Exists);

        return new RunSettings
        {
            RootSuffix = suffix,
            IdePath = Existing(Read("IDE") ?? findIde()),
            VsixPath = Existing(
                Read("VSIX") ?? Path.Combine(Repository, @"_live-test\builds", configuration, "NetVsMcp.Vsix.vsix")),
            InstalledDllPath = Existing(findInstalledDll(suffix)),
            Endpoint = endpoint,
            Configuration = configuration,
            Lcid = int.Parse(Read("LCID") ?? "1033", CultureInfo.InvariantCulture),
            Visible = Read("VISIBLE") != "0",
            KeepOpen = variable(KeepOpenVariable) == "1" && variable(PerformanceVariable) != "1",
            BrowserPath = browser is null ? null : Existing(browser),
            RunsDirectory = Path.GetFullPath(Read("RUNS") ?? Path.Combine(Repository, @"_live-test\e2e")),
            FixtureSource = Path.GetFullPath(Read("FIXTURES") ?? Path.Combine(Repository, @"QA\fixtures")),
        };
    }

    internal static string PipeOf(string configuration) =>
        (configuration == "Release" ? "netvs-mcp-" : "netvs-mcp-debug-") + WindowsIdentity.GetCurrent().User!.Value;

    /// <summary>
    /// A Release build under test must not meet the user's own instances: they would answer for it, and router cases
    /// would take the router from them.
    /// </summary>
    internal void RequireNoOtherRouter(IEnumerable<string> pipes)
    {
        if (IsRelease && pipes.Contains(PipeName))
        {
            throw new BlockedException("A Visual Studio with the Release build of NetVsMcp is open. It shares its port "
                + "and pipe with the build under test. Close every such Visual Studio and run again.");
        }
    }

    private static bool IsSet(string name) => Environment.GetEnvironmentVariable(name) == "1";

    private static string Existing(string path) =>
        File.Exists(path) ? Path.GetFullPath(path) : throw new BlockedException($"File not found: {path}");

    private static string FindRepository()
    {
        for (var directory =
            new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "NetVsMcp.slnx")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("The tests must run from a build inside the repository.");
    }

    /// <summary>
    /// Visual Studio gives each installed extension a random folder, so the installed DLL is looked up in the hive.
    /// </summary>
    internal static string FindInstalledDll(string suffix)
    {
        var root = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            @"Microsoft\VisualStudio");

        var found = Directory.EnumerateDirectories(root, "*" + suffix)
            .Where(hive => Regex.IsMatch(Path.GetFileName(hive), $@"^\d+\.\d+_[0-9a-f]+{Regex.Escape(suffix)}$"))
            .Select(hive => Path.Combine(hive, "Extensions"))
            .Where(Directory.Exists)
            .SelectMany(extensions =>
                Directory.EnumerateFiles(extensions, "NetVsMcp.Vsix.dll", SearchOption.AllDirectories))
            .ToArray();

        return found.Length == 1
            ? found[0]
            : throw new BlockedException("Expected one installed NetVsMcp extension in the "
                + $"{(suffix.Length > 0 ? suffix : "normal")} hive, found {found.Length}.");
    }

    private static string FindIde()
    {
        var vswhere = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            @"Microsoft Visual Studio\Installer\vswhere.exe");

        var output = ProcessRunner.Run(vswhere, ["-latest", "-prerelease", "-property", "productPath"]).Output.Trim();

        return output.Length > 0
            ? output
            : throw new BlockedException("Visual Studio was not found; set NETVSMCP_E2E_IDE.");
    }
}

/// <summary>Something the case needs is missing. The case fails as blocked and never counts as passed.</summary>
internal sealed class BlockedException(string message) : Exception(message);
