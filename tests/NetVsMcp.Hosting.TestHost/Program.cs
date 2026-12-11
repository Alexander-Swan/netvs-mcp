using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Protocol;
using NetVsMcp.Contracts.Sessions;
using NetVsMcp.Broker.Services;
using NetVsMcp.Contracts;
using System.IO.Pipes;
using StreamJsonRpc;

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
    if (command.StartsWith("handoff "))
    {
        var target = int.Parse(command.Substring(8));
        using var pipe = new NamedPipeClientStream(".", options.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
        pipe.Connect(5000);
        using var rpc = new JsonRpc(pipe);
        var management = rpc.Attach<IRouterManagementRpc>();
        rpc.StartListening();
        var sessionId = "target-" + target;
        var registration = new VsSessionRegistration(sessionId, target, "18.0", "Community", null, null, null, DebuggerMode.Design, false, []);
        var registered = rpc.InvokeAsync<ToolResponse>("RegisterAsync", registration).GetAwaiter().GetResult();
        var accepted = registered.Success && management.RequestRouterHandoffAsync(sessionId, default).GetAwaiter().GetResult();
        Console.WriteLine(accepted ? "accepted" : "rejected");
    }
}
host.Dispose();
host.Completion.GetAwaiter().GetResult();
