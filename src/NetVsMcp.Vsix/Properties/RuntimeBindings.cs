using Microsoft.VisualStudio.Shell;

// The MCP SDK references the base SSE assembly identity. Its servicing package
// has a newer assembly revision; VS does not load a library's app.config redirects.
[assembly: ProvideBindingRedirection(AssemblyName = "System.Net.ServerSentEvents",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "10.0.0.0", OldVersionUpperBound = "10.0.0.7", NewVersion = "10.0.0.7",
    GenerateCodeBase = true)]

// Route the extension runtime to the serviced copies explicitly shipped in the VSIX.
[assembly: ProvideBindingRedirection(AssemblyName = "System.Text.Json",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "10.0.0.0", OldVersionUpperBound = "10.0.0.16", NewVersion = "10.0.0.16",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "System.Text.Encodings.Web",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "10.0.0.0", OldVersionUpperBound = "10.0.0.16", NewVersion = "10.0.0.16",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "System.IO.Pipelines",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "10.0.0.0", OldVersionUpperBound = "10.0.0.16", NewVersion = "10.0.0.16",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "Microsoft.Bcl.AsyncInterfaces",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "6.0.0.0", OldVersionUpperBound = "10.0.0.16", NewVersion = "10.0.0.16",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "System.Memory",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "4.0.1.2", OldVersionUpperBound = "4.0.5.0", NewVersion = "4.0.5.0",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "System.Buffers",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "4.0.3.0", OldVersionUpperBound = "4.0.5.0", NewVersion = "4.0.5.0",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "System.Threading.Tasks.Extensions",
    PublicKeyToken = "cc7b13ffcd2ddd51", Culture = "neutral",
    OldVersionLowerBound = "4.2.0.1", OldVersionUpperBound = "4.2.4.0", NewVersion = "4.2.4.0",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "System.Runtime.CompilerServices.Unsafe",
    PublicKeyToken = "b03f5f7f11d50a3a", Culture = "neutral",
    OldVersionLowerBound = "6.0.0.0", OldVersionUpperBound = "6.0.3.0", NewVersion = "6.0.3.0",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "System.Numerics.Vectors",
    PublicKeyToken = "b03f5f7f11d50a3a", Culture = "neutral",
    OldVersionLowerBound = "4.1.0.0", OldVersionUpperBound = "4.1.6.0", NewVersion = "4.1.6.0",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "MessagePack",
    PublicKeyToken = "b4a0369545f0a1be", Culture = "neutral",
    OldVersionLowerBound = "2.5.0.0", OldVersionUpperBound = "2.5.0.0", NewVersion = "2.5.0.0",
    GenerateCodeBase = true)]
[assembly: ProvideBindingRedirection(AssemblyName = "MessagePack.Annotations",
    PublicKeyToken = "b4a0369545f0a1be", Culture = "neutral",
    OldVersionLowerBound = "2.5.0.0", OldVersionUpperBound = "2.5.0.0", NewVersion = "2.5.0.0",
    GenerateCodeBase = true)]
