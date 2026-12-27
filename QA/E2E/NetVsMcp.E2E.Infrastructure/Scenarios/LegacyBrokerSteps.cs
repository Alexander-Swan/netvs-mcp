using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.Win32;
using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Infrastructure.Scenarios;

/// <summary>
/// The extension ends the separate broker program of old versions when Visual Studio starts. Here two harmless
/// stand-ins run while a second test instance starts: one of the build under test, which has to end, and one of the
/// other build, which has to stay.
/// </summary>
internal sealed class LegacyBrokerSteps(ContractSteps test)
{
    internal const string NotAutomated =
        "Not carried out live: an old Run entry in the registry, a broker of another Windows user, and that the "
            + "cleanup comes before the router starts. The unit tests cover the first two with a key and a user of "
            + "their own.";

    private const string Program = "NetVsMcp.Broker.exe";
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    public async Task CleanUpDuringAStart()
    {
        await UnitTests.Passed(
            test,
            UnitTests.Vsix,
            "LegacyBrokerMigrationTests",
            "RemovesOnlyTheLegacyStartupValueAndCanRunRepeatedly",
            "StartupCleanupRespectsManagedAssemblyChannel",
            "RemovesMissingReleaseStartupButLeavesDebugAndUnrelatedCommandsAlone",
            "DoesNotTreatAnUnidentifiedExistingExecutableAsAConfirmedBroker",
            "StopsOnlyVerifiedSameUserSameChannelLegacyProcess");

        test.Run.RequireLaunchBuild();
        var ownBuild = test.Run.Settings.Configuration;
        var otherBuild = test.Run.Settings.IsRelease ? "Debug" : "Release";
        var root = test.Run.Evidence.PathOf("legacy-brokers");
        var entries = StartupEntries();
        using var own = Start(Path.Combine(root, ownBuild), ownBuild);
        using var other = Start(Path.Combine(root, otherBuild), otherBuild);

        try
        {
            test.Check(!own.HasExited && !other.HasExited, "Both stand-ins run.");
            await StartAnotherVisualStudio();

            test.Check(own.WaitForExit(10_000), "The start ended the old broker of the build under test.");

            test.Check(
                !File.Exists(Path.Combine(root, ownBuild, Program))
                    && Directory.GetFiles(Path.Combine(root, ownBuild), Program + ".retired-*").Length == 1,
                "Its program was renamed, so an old extension cannot start it again.");

            test.Check(!other.HasExited, "The broker of the other build still runs.");
            test.Check(File.Exists(Path.Combine(root, otherBuild, Program)), "Its program is still there.");

            test.Check(
                entries.SequenceEqual(StartupEntries()),
                $"The {entries.Length} programs that start with Windows are the same as before.");
        }
        finally
        {
            End(own);
            End(other);
        }
    }

    private async Task StartAnotherVisualStudio()
    {
        var launched = (await test.Client.CallAsync(
            new VsLaunchInstance(test.Run.Files.MainSolution, experimental: true, timeoutSeconds: 240),
            route: false)).Require("vs_launch_instance");

        var session = launched as string ?? launched.GetString("sessionId");
        test.Check(session is not null, $"Another test Visual Studio started and registered: {session}.");

        // Case cleanup closes the instance when this does not.
        await test.Client.CallAsync(new VsCloseInstance(timeoutSeconds: 60, sessionId: session), route: false);
    }

    private static string[] StartupEntries()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);

        return key is null ? [] :
        [
            .. key.GetValueNames()
                .Order(StringComparer.Ordinal)
                .Select(name => $"{name}={key.GetValue(name)}")
        ];
    }

    /// <summary>A program with the old name that only waits, and ends by itself after ten minutes.</summary>
    internal static Process Start(string folder, string channel)
    {
        Directory.CreateDirectory(folder);
        var program = Path.Combine(folder, Program);

        var framework = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.Windows),
            @"Microsoft.NET\Framework64\v4.0.30319\mscorlib.dll");

        var source = $$"""
            [assembly: System.Reflection.AssemblyConfiguration("{{channel}}")]
            public class Broker { public static void Main() { System.Threading.Thread.Sleep(600000); } }
            """;

        var result = CSharpCompilation.Create(
            "NetVsMcp.Broker",
            [CSharpSyntaxTree.ParseText(source)],
            [MetadataReference.CreateFromFile(framework)],
            new CSharpCompilationOptions(OutputKind.ConsoleApplication)).Emit(program);

        if (!result.Success)
        {
            throw new InvalidOperationException("The stand-in did not compile: "
                + string.Join("; ", result.Diagnostics));
        }

        // The extension reads the build from the DLL next to the program.
        File.Copy(program, Path.ChangeExtension(program, ".dll"));

        return Process.Start(new ProcessStartInfo(program) { UseShellExecute = false, CreateNoWindow = true })!;
    }

    private static void End(Process process)
    {
        if (!process.HasExited)
        {
            process.Kill();
            process.WaitForExit(5_000);
        }
    }
}
