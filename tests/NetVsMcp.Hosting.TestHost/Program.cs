using NetVsMcp.Broker.Services;

var root = args[2];
var options = new BrokerOptions($"http://127.0.0.1:{args[1]}/mcp", args[0] + "-pipe", LogsDirectory: root,
    SessionsDirectory: Path.Combine(root, "Sessions"), SettingsFilePath: Path.Combine(root, "settings.json"));
using var host = new ExtensionRouterHost("Local\\" + args[0], () => new BrokerRuntime(options, new SessionRegistry()));
host.Start();
Console.WriteLine("started");
while (Console.ReadLine() is { } command)
{
    if (command == "status") Console.WriteLine(host.IsRouter ? "router" : host.LastError is { } error ? "error: " + error : "follower");
    if (command == "crash") Environment.Exit(17);
    if (command == "exit") break;
}
host.Dispose();
host.Completion.GetAwaiter().GetResult();
