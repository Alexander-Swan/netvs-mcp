using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NetVsMcp.E2E.Infrastructure.VisualStudio;

internal sealed record JobResult(int ExitCode, int[] EndedDescendants);

/// <summary>
/// Runs a program that starts Visual Studio instances of its own. They all belong to a Windows job, so none of them
/// outlives the program, not even when the test process is killed. Nothing else can enter the job.
/// </summary>
internal static partial class OwnedJob
{
    private const uint KillOnClose = 0x2000;

    public static async Task<JobResult> RunAsync(
        string file,
        IEnumerable<string> arguments,
        string log,
        TimeSpan timeout)
    {
        var start = new ProcessStartInfo(file, arguments)
        {
            WorkingDirectory = RunSettings.Repository,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        // The test host sets these for itself; a Visual Studio started below must not inherit them.
        foreach (var name in start.Environment.Keys
            .Where(key => key.StartsWith("MSBUILD", StringComparison.OrdinalIgnoreCase))
            .ToArray())
        {
            start.Environment.Remove(name);
        }

        var job = CreateJobObject(0, null);
        Require(job != 0);

        try
        {
            var limits = new ExtendedLimits { LimitFlags = KillOnClose };
            Require(SetInformationJobObject(job, 9, ref limits, (uint)Marshal.SizeOf<ExtendedLimits>()));
            using var process = Process.Start(start)!;

            try
            {
                // The program is still loading its runtime, so it has no children yet.
                Require(AssignProcessToJobObject(job, process.Handle));
            }
            catch
            {
                process.Kill(entireProcessTree: true);

                throw;
            }

            process.StandardInput.Close();
            await using var writer = new StreamWriter(log) { AutoFlush = true };
            var gate = new Lock();

            void Write(object _, DataReceivedEventArgs line)
            {
                if (line.Data is null)
                {
                    return;
                }

                lock (gate) writer.WriteLine(line.Data);
            }

            process.OutputDataReceived += Write;
            process.ErrorDataReceived += Write;
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            // Waiting for the end of the output as well could take forever: a descendant may hold it open.
            var ended = await Wait.UntilAsync(() => process.HasExited, timeout, TimeSpan.FromMilliseconds(500));
            var left = Members(job);

            Require(TerminateJobObject(job, 1));
            process.WaitForExit();

            if (!ended)
            {
                throw new TimeoutException($"{Path.GetFileName(file)} did not end within {timeout.TotalMinutes:0.#} "
                    + $"minutes; it and the {left.Length} processes of its job were ended. See {log}.");
            }

            return new JobResult(process.ExitCode, left);
        }
        finally
        {
            CloseHandle(job);
        }
    }

    private static int[] Members(nint job)
    {
        const int Size = 65536;
        var buffer = Marshal.AllocHGlobal(Size);

        try
        {
            Require(QueryInformationJobObject(job, 3, buffer, Size, 0));

            return [.. Enumerable.Range(0, Marshal.ReadInt32(buffer, 4)).Select(i =>
                (int)Marshal.ReadIntPtr(buffer, 8 + i * nint.Size))];
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static void Require(bool succeeded)
    {
        if (!succeeded)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }
    }

    /// <summary>JOBOBJECT_EXTENDED_LIMIT_INFORMATION, of which only the flags are used.</summary>
    [StructLayout(LayoutKind.Explicit, Size = 144)]
    private struct ExtendedLimits
    {
        [FieldOffset(16)] public uint LimitFlags;
    }

    [LibraryImport(
        "kernel32.dll",
        EntryPoint = "CreateJobObjectW",
        SetLastError = true,
        StringMarshalling = StringMarshalling.Utf16)]
    private static partial nint CreateJobObject(nint attributes, string? name);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool SetInformationJobObject(nint job, int type, ref ExtendedLimits data, uint size);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool QueryInformationJobObject(nint job, int type, nint data, uint size, nint length);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AssignProcessToJobObject(nint job, nint process);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool TerminateJobObject(nint job, uint code);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(nint handle);
}
