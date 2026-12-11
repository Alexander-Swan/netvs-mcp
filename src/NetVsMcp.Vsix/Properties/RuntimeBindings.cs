using Microsoft.VisualStudio.Shell;

// The MCP SDK references the base SSE assembly identity. Its servicing package
// has a newer assembly revision; VS does not load a library's app.config redirects.
[assembly: ProvideBindingRedirection(AssemblyName = "System.Net.ServerSentEvents",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "10.0.0.0", OldVersionUpperBound = "10.0.0.7", NewVersion = "10.0.0.7",
    GenerateCodeBase = true)]
