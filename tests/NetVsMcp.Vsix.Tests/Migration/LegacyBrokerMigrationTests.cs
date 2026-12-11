using System;
using System.IO;
using System.Diagnostics;
using System.Security.Principal;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Win32;
using NetVsMcp.Vsix.Migration;

namespace NetVsMcp.Vsix.Tests.Migration;

public sealed class LegacyBrokerMigrationTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "NetVsMcp-Migration-" + Guid.NewGuid().ToString("N"));

    [Fact]
    public void RemovesOnlyTheLegacyStartupValueAndCanRunRepeatedly()
    {
        var keyPath = @"Software\NetVsMcp\MigrationTests\" + Guid.NewGuid().ToString("N");
        try
        {
            using var key = Registry.CurrentUser.CreateSubKey(keyPath);
            key.SetValue("Unrelated", "keep");
            var missing = "\"" + Path.Combine(directory, "NetVsMcp.Broker.exe") + "\"";
            key.SetValue(LegacyBrokerMigration.RunValueName, missing);
            LegacyBrokerMigration.RemoveStartupEntry(key, "Debug");
            Assert.Equal(missing, key.GetValue(LegacyBrokerMigration.RunValueName));
            LegacyBrokerMigration.RemoveStartupEntry(key, "Release");
            LegacyBrokerMigration.RemoveStartupEntry(key, "Release");
            Assert.Null(key.GetValue(LegacyBrokerMigration.RunValueName));
            Assert.Equal("keep", key.GetValue("Unrelated"));
        }
        finally { Registry.CurrentUser.DeleteSubKeyTree(keyPath, throwOnMissingSubKey: false); }
    }

    [Theory]
    [InlineData("Debug", "Debug", true)]
    [InlineData("Release", "Release", true)]
    [InlineData("Debug", "Release", false)]
    [InlineData("Release", "Debug", false)]
    public void StartupCleanupRespectsManagedAssemblyChannel(string installed, string current, bool expected)
    {
        Directory.CreateDirectory(directory);
        var executable = Path.Combine(directory, "NetVsMcp.Broker.exe");
        File.WriteAllText(executable, "native apphost placeholder");
        var compilation = CSharpCompilation.Create("NetVsMcp.Broker",
            new[] { CSharpSyntaxTree.ParseText("[assembly: System.Reflection.AssemblyConfiguration(\"" + installed + "\")] public class Broker {}") },
            new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
            new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary));
        var result = compilation.Emit(Path.ChangeExtension(executable, ".dll"));
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        Assert.Equal(installed, LegacyBrokerMigration.ReadChannel(executable));
        Assert.Equal(expected, LegacyBrokerMigration.ShouldRemoveStartup("\"" + executable + "\"", current));
    }

    [Fact]
    public void RemovesMissingReleaseStartupButLeavesDebugAndUnrelatedCommandsAlone()
    {
        var missing = "\"" + Path.Combine(directory, "NetVsMcp.Broker.exe") + "\"";
        Assert.True(LegacyBrokerMigration.ShouldRemoveStartup(missing, "Release"));
        Assert.False(LegacyBrokerMigration.ShouldRemoveStartup(missing, "Debug"));
        Assert.False(LegacyBrokerMigration.ShouldRemoveStartup("\"C:\\Other\\Other.exe\"", "Release"));
        Assert.False(LegacyBrokerMigration.ShouldRemoveStartup(null, "Release"));
        Assert.False(LegacyBrokerMigration.ShouldRemoveStartup("\"unterminated", "Release"));
    }

    [Fact]
    public void DoesNotTreatAnUnidentifiedExistingExecutableAsAConfirmedBroker()
    {
        Directory.CreateDirectory(directory);
        var executable = Path.Combine(directory, "NetVsMcp.Broker.exe");
        File.WriteAllText(executable, "unknown file");
        Assert.False(LegacyBrokerMigration.ShouldRemoveStartup("\"" + executable + "\"", "Release"));
    }

    [Fact]
    public void StopsOnlyVerifiedSameUserSameChannelLegacyProcess()
    {
        Directory.CreateDirectory(directory);
        var executable = Path.Combine(directory, "NetVsMcp.Broker.exe");
        var compilation = CSharpCompilation.Create("NetVsMcp.Broker",
            new[] { CSharpSyntaxTree.ParseText("[assembly: System.Reflection.AssemblyConfiguration(\"Debug\")] public class Broker { public static void Main() { System.Threading.Thread.Sleep(60000); } }") },
            new[] { MetadataReference.CreateFromFile(typeof(object).Assembly.Location) },
            new CSharpCompilationOptions(OutputKind.ConsoleApplication));
        var result = compilation.Emit(executable);
        Assert.True(result.Success, string.Join(Environment.NewLine, result.Diagnostics));
        File.Copy(executable, Path.ChangeExtension(executable, ".dll"));
        using var process = Process.Start(new ProcessStartInfo(executable) { UseShellExecute = false, CreateNoWindow = true })!;
        try
        {
            var sid = WindowsIdentity.GetCurrent().User!.Value;
            Assert.False(LegacyBrokerMigration.StopLegacyBroker(process, "different-user", "Debug"));
            Assert.False(LegacyBrokerMigration.StopLegacyBroker(process, sid, "Release"));
            Assert.False(process.HasExited);
            Assert.True(LegacyBrokerMigration.StopLegacyBroker(process, sid, "Debug"));
            Assert.True(process.HasExited);
            Assert.False(LegacyBrokerMigration.RetireLegacyExecutable(executable, "Release"));
            Assert.True(File.Exists(executable));
            Assert.True(LegacyBrokerMigration.RetireLegacyExecutable(executable, "Debug"));
            Assert.False(File.Exists(executable));
            Assert.Single(Directory.GetFiles(directory, "NetVsMcp.Broker.exe.retired-*"));
            Assert.False(LegacyBrokerMigration.RetireLegacyExecutable(executable, "Debug"));
        }
        finally { if (!process.HasExited) { process.Kill(); process.WaitForExit(); } }
    }

    public void Dispose() { if (Directory.Exists(directory)) Directory.Delete(directory, recursive: true); }
}
