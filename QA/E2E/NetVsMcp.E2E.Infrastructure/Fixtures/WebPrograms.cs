using System.Net;
using System.Net.Http.Json;
using System.Net.Sockets;
using System.Text.Json;

namespace NetVsMcp.E2E.Infrastructure.Fixtures;

/// <summary>
/// The four web applications and a browser with its own profile and debugging port. The user's browser is never used.
/// </summary>
internal sealed class WebPrograms(FixtureFiles files, Evidence evidence, string? browserPath)
{
    private static readonly (string Name, string Project, string Url)[] Applications =
    [
        ("QaWeb", "QaWeb/QaWeb.csproj", "http://127.0.0.1:5185/"),
        ("QaBlazor", "QaBlazor/QaBlazor.csproj", "http://127.0.0.1:5186/counter"),
        ("QaBlazorWasm", "QaBlazorWasm/QaBlazorWasm.csproj", "http://127.0.0.1:5187/counter"),
        ("QaBlazorAuto", "QaBlazorAuto/QaBlazorAuto/QaBlazorAuto.csproj", "http://127.0.0.1:5188/counter"),
    ];

    private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };

    private readonly Dictionary<string, Process> _applications = [];
    private Process? _browser;

    public bool IsRunning => _applications.Count > 0 || _browser is not null;

    /// <summary>The debugging address of the run's own browser, once it runs.</summary>
    public string? DebuggingEndpoint { get; private set; }

    /// <summary>
    /// Starts the application behind a URL and opens the URL in the run's browser. Returns the URLs of all tabs.
    /// </summary>
    public async Task<string[]> OpenAsync(string url)
    {
        await StartApplicationAsync(new Uri(url).Port);
        await StartBrowserAsync();

        if ((await TabsAsync()).Any(tab => tab.Contains(url)))
        {
            return await TabsAsync();
        }

        using var request =
            new HttpRequestMessage(HttpMethod.Put, $"{DebuggingEndpoint}/json/new?{Uri.EscapeDataString(url)}");

        (await Http.SendAsync(request)).EnsureSuccessStatusCode();
        await Wait.UntilAsync(async () => (await TabsAsync()).Any(tab => tab.Contains(url)), TimeSpan.FromSeconds(15));

        return await TabsAsync();
    }

    public async Task<string[]> TabsAsync()
    {
        await StartBrowserAsync();

        return [.. (await PagesAsync())
            .Select(page => page.Url)
            .Order(StringComparer.Ordinal)];
    }

    /// <summary>The debugging socket of the tab that shows a URL.</summary>
    public async Task<Uri> DebuggingSocketAsync(string url) =>
        new((await PagesAsync()).First(page => page.Url.Contains(url)).Socket);

    public IReadOnlyList<string> StopAll()
    {
        var stopped = new List<string>();

        foreach (var (name, process) in _applications
            .Append(new("browser", _browser!))
            .Where(application => application.Value is not null)
            .ToArray())
        {
            if (!process.HasExited)
            {
                process.Kill(entireProcessTree: true);
                process.WaitForExit(10_000);
                stopped.Add($"{name} {process.Id}");
            }
        }

        _applications.Clear();
        _browser = null;
        DebuggingEndpoint = null;

        return stopped;
    }

    private async Task StartApplicationAsync(int port)
    {
        var (name, project, url) = Applications.First(application => new Uri(application.Url).Port == port);

        if (_applications.TryGetValue(name, out var running) && !running.HasExited && await AnswersAsync(url))
        {
            return;
        }

        if (await IsPortUsedAsync(port))
        {
            throw new BlockedException($"Port {port} for {name} is used by a program this run did not start.");
        }

        await files.BuildIfMissingAsync(project, $"{Path.GetDirectoryName(project)}/bin/Debug/net10.0/{name}.dll");

        var path = files.PathOf(project);
        var log = evidence.PathOf($"web-{name}.log");

        // The command shell writes the log, so nothing here has to read the output while the application runs.
        var process = Process.Start(new ProcessStartInfo(
            "cmd.exe",
            $"/d /s /c \"dotnet run --no-build --project \"{path}\" --launch-profile {name} > \"{log}\" 2>&1\"")
        {
            WorkingDirectory = Path.GetDirectoryName(path)!,
            CreateNoWindow = true,
        })!;

        _applications[name] = process;

        if (!await Wait.UntilAsync(async () => process.HasExited || await AnswersAsync(url), TimeSpan.FromSeconds(90))
            || process.HasExited)
        {
            throw new BlockedException($"{name} did not answer {url}; see {log}.");
        }
    }

    private async Task StartBrowserAsync()
    {
        if (_browser is { HasExited: false }
            && DebuggingEndpoint is not null
            && await AnswersAsync(DebuggingEndpoint + "/json/version"))
        {
            return;
        }

        if (browserPath is null)
        {
            throw new BlockedException("No Chrome or Edge for the run's own browser; set NETVSMCP_E2E_BROWSER.");
        }

        var endpoint = $"http://127.0.0.1:{FreePort()}";

        _browser = Process.Start(
            browserPath,
            [
                $"--remote-debugging-port={new Uri(endpoint).Port}",
                $"--user-data-dir={evidence.PathOf("browser-profile")}",
                "--no-first-run",
                "--no-default-browser-check", "--disable-background-networking", "--disable-sync",
                    "--disable-features=Translate,OptimizationHints", "about:blank",
            ]);

        if (!await Wait.UntilAsync(() => AnswersAsync(endpoint + "/json/version"), TimeSpan.FromSeconds(30)))
        {
            throw new BlockedException("The run's own browser did not open its debugging port.");
        }

        DebuggingEndpoint = endpoint;
    }

    private async Task<(string Url, string Socket)[]> PagesAsync()
    {
        var targets = await Http.GetFromJsonAsync<JsonElement[]>(DebuggingEndpoint + "/json/list") ?? [];

        return [.. targets
            .Where(target => target.GetProperty("type").GetString() == "page")
            .Select(target =>
                (target.GetProperty("url").GetString()!, target.TryGetProperty("webSocketDebuggerUrl", out var socket)
                    ? socket.GetString()!
                    : ""))];
    }

    private static async Task<bool> AnswersAsync(string url)
    {
        try
        {
            using var response = await Http.GetAsync(url);

            return (int)response.StatusCode < 500;
        }
        catch (Exception exception) when (exception is HttpRequestException or OperationCanceledException)
        {
            return false;
        }
    }

    private static async Task<bool> IsPortUsedAsync(int port)
    {
        using var client = new TcpClient();

        try
        {
            await client.ConnectAsync(IPAddress.Loopback, port);

            return true;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    private static int FreePort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();

        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }
}
