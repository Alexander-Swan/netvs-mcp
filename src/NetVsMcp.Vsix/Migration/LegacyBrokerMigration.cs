using System;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Collections.Generic;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Security.Principal;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace NetVsMcp.Vsix.Migration;

internal static class LegacyBrokerMigration
{
    internal const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string RunValueName = "NetVsMcp.Broker";
#if DEBUG
    private const string Channel = "Debug";
#else
    private const string Channel = "Release";
#endif

    // Run before router election. No completion marker: failures are retried on the next VS startup.
    internal static Task RunAsync(CancellationToken cancellationToken) => Task.Run(() =>
    {
        using var gate = new Mutex(false, @"Local\NetVsMcp.LegacyMigration." + Channel);
        var owns = false;
        try
        {
            try { owns = WaitHandle.WaitAny(new WaitHandle[] { cancellationToken.WaitHandle, gate }) == 1; }
            catch (AbandonedMutexException) { owns = true; }
            if (!owns) return;
            try
            {
                using var key = Registry.CurrentUser.OpenSubKey(RunKeyPath, writable: true);
                RemoveStartupEntry(key, Channel);
            }
            catch (Exception ex) { Trace.TraceWarning("NetVsMcp legacy startup cleanup failed: {0}", ex); }

            var sid = WindowsIdentity.GetCurrent().User?.Value;
            var retiredPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var process in Process.GetProcessesByName("NetVsMcp.Broker"))
            using (process)
            {
                cancellationToken.ThrowIfCancellationRequested();
                try
                {
                    var path = process.MainModule?.FileName;
                    if (StopLegacyBroker(process, sid, Channel) && path is not null) retiredPaths.Add(path);
                }
                catch (Exception ex) { Trace.TraceWarning("NetVsMcp legacy broker cleanup failed: {0}", ex); }
            }
            foreach (var path in retiredPaths)
            {
                try { RetireLegacyExecutable(path, Channel); }
                catch (Exception ex) { Trace.TraceWarning("NetVsMcp legacy executable retirement failed: {0}", ex); }
            }
        }
        finally { if (owns) gate.ReleaseMutex(); }
    }, cancellationToken);

    internal static void RemoveStartupEntry(RegistryKey? key, string channel)
    {
        if (ShouldRemoveStartup(key?.GetValue(RunValueName) as string, channel))
            key!.DeleteValue(RunValueName, throwOnMissingValue: false);
    }

    internal static bool RetireLegacyExecutable(string path, string channel)
    {
        if (!File.Exists(path) || !IsBrokerPath(path) ||
            !string.Equals(ReadChannel(path), channel, StringComparison.OrdinalIgnoreCase)) return false;
        // Preserve a reversible backup while preventing already-loaded old extensions from relaunching it.
        File.Move(path, path + ".retired-" + Guid.NewGuid().ToString("N"));
        return true;
    }

    internal static bool StopLegacyBroker(Process process, string? sid, string channel)
    {
        // Retain this process handle throughout verification and shutdown; PID reuse cannot redirect Kill.
        _ = process.Handle;
        using var record = new ManagementObject("Win32_Process.Handle='" + process.Id + "'");
        using var owner = record.InvokeMethod("GetOwnerSid", null, null);
        if (sid is null || !string.Equals(owner?["Sid"] as string, sid, StringComparison.Ordinal)) return false;
        var path = process.MainModule?.FileName;
        if (!IsBrokerPath(path) || !string.Equals(ReadChannel(path!), channel, StringComparison.OrdinalIgnoreCase)) return false;
        process.CloseMainWindow();
        if (!process.WaitForExit(2000))
        {
            process.Kill();
            if (!process.WaitForExit(5000)) throw new TimeoutException("Legacy broker did not exit.");
        }
        return true;
    }

    internal static bool ShouldRemoveStartup(string? command, string channel)
    {
        var path = StartupExecutable(command);
        if (!IsBrokerPath(path)) return false;
        var configuration = ReadChannel(path!);
        // The historical Run entry is Release. Remove stale entries even after its files were removed.
        return string.Equals(configuration, channel, StringComparison.OrdinalIgnoreCase) ||
            (configuration is null && channel == "Release" && !File.Exists(path));
    }

    internal static string? StartupExecutable(string? command)
    {
        command = command?.Trim();
        if (string.IsNullOrEmpty(command)) return null;
        if (command![0] != '"') return command;
        var end = command.IndexOf('"', 1);
        return end > 1 ? command.Substring(1, end - 1) : null;
    }

    private static bool IsBrokerPath(string? path) => !string.IsNullOrWhiteSpace(path) &&
        string.Equals(Path.GetFileName(path), "NetVsMcp.Broker.exe", StringComparison.OrdinalIgnoreCase);

    internal static string? ReadChannel(string executable)
    {
        try
        {
            // Modern .NET apphosts are native: inspect their adjacent managed assembly without loading it into VS.
            using var stream = File.OpenRead(Path.ChangeExtension(executable, ".dll"));
            using var pe = new PEReader(stream);
            var metadata = pe.GetMetadataReader();
            if (metadata.GetString(metadata.GetAssemblyDefinition().Name) != "NetVsMcp.Broker") return null;
            foreach (var handle in metadata.GetAssemblyDefinition().GetCustomAttributes())
            {
                var attribute = metadata.GetCustomAttribute(handle);
                if (attribute.Constructor.Kind != HandleKind.MemberReference) continue;
                var constructor = metadata.GetMemberReference((MemberReferenceHandle)attribute.Constructor);
                if (constructor.Parent.Kind != HandleKind.TypeReference) continue;
                var type = metadata.GetTypeReference((TypeReferenceHandle)constructor.Parent);
                if (metadata.GetString(type.Namespace) != "System.Reflection" ||
                    metadata.GetString(type.Name) != "AssemblyConfigurationAttribute") continue;
                var value = metadata.GetBlobReader(attribute.Value);
                if (value.ReadUInt16() == 1) return value.ReadSerializedString();
            }
        }
        catch (Exception ex) { Trace.TraceInformation("NetVsMcp could not identify legacy broker channel: {0}", ex.Message); }
        return null;
    }
}
