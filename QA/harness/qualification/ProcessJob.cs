using System;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;

namespace NetVsMcp.Regression
{
    // Only descendants of a worker created suspended by this owner can enter this job.
    // Closing the non-inheritable job handle kills them even if the supervisor crashes.
    public sealed class ProcessJob : IDisposable
    {
        private IntPtr job, process;
        public int ProcessId { get; private set; }

        public static ProcessJob Start(string executable, string[] arguments, string directory, string output)
        {
            var owner = new ProcessJob();
            var info = new ProcessInformation();
            try
            {
                owner.job = CreateJobObject(IntPtr.Zero, null);
                Check(owner.job != IntPtr.Zero);
                var limits = new ExtendedLimits();
                limits.Basic.LimitFlags = 0x2000; // JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE
                Check(SetInformationJobObject(owner.job, 9, ref limits, (uint)Marshal.SizeOf<ExtendedLimits>()));
                using (var log = new FileStream(output, FileMode.Create, FileAccess.Write, FileShare.ReadWrite))
                using (var input = new FileStream(output + ".stdin", FileMode.Create, FileAccess.ReadWrite, FileShare.ReadWrite))
                {
                    var logHandle = log.SafeFileHandle.DangerousGetHandle();
                    var inputHandle = input.SafeFileHandle.DangerousGetHandle();
                    Check(SetHandleInformation(logHandle, 1, 1));
                    Check(SetHandleInformation(inputHandle, 1, 1));
                    var startup = new StartupInfo { Size = Marshal.SizeOf<StartupInfo>(), Flags = 0x100,
                        Input = inputHandle, Output = logHandle, Error = logHandle };
                    var command = new StringBuilder(string.Join(" ", new[] { executable }.Concat(arguments).Select(Quote)));
                    Check(CreateProcess(executable, command, IntPtr.Zero, IntPtr.Zero, true,
                        0x08000004, IntPtr.Zero, directory, ref startup, out info)); // NO_WINDOW | SUSPENDED
                }
                owner.process = info.Process;
                owner.ProcessId = checked((int)info.ProcessId);
                Check(AssignProcessToJobObject(owner.job, owner.process));
                Check(ResumeThread(info.Thread) != uint.MaxValue);
                return owner;
            }
            catch
            {
                if (info.Process != IntPtr.Zero)
                {
                    TerminateProcess(info.Process, 1);
                    if (owner.process == IntPtr.Zero) CloseHandle(info.Process);
                }
                owner.Dispose();
                throw;
            }
            finally { if (info.Thread != IntPtr.Zero) CloseHandle(info.Thread); }
        }

        public bool Wait(int milliseconds)
        {
            var result = WaitForSingleObject(process, checked((uint)milliseconds));
            if (result == uint.MaxValue) throw new Win32Exception();
            return result == 0;
        }

        public int ExitCode
        {
            get { Check(GetExitCodeProcess(process, out var code)); return unchecked((int)code); }
        }

        public int[] ActiveProcessIds()
        {
            var buffer = Marshal.AllocHGlobal(65536);
            try
            {
                Check(QueryInformationJobObject(job, 3, buffer, 65536, IntPtr.Zero));
                var assigned = Marshal.ReadInt32(buffer, 0);
                var listed = Marshal.ReadInt32(buffer, 4);
                if (assigned != listed) throw new InvalidOperationException("The job process list was truncated; cleanup cannot be certified.");
                return Enumerable.Range(0, listed).Select(i => checked((int)Marshal.ReadIntPtr(buffer, 8 + i * IntPtr.Size).ToInt64())).ToArray();
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        public void Terminate() { if (job != IntPtr.Zero) Check(TerminateJobObject(job, 1)); }

        public void Dispose()
        {
            if (job != IntPtr.Zero) { CloseHandle(job); job = IntPtr.Zero; }
            if (process != IntPtr.Zero) { CloseHandle(process); process = IntPtr.Zero; }
        }

        private static string Quote(string argument)
        {
            var text = new StringBuilder("\"");
            var slashes = 0;
            foreach (var character in argument)
            {
                if (character == '\\') { slashes++; continue; }
                text.Append('\\', character == '"' ? slashes * 2 + 1 : slashes);
                text.Append(character);
                slashes = 0;
            }
            return text.Append('\\', slashes * 2).Append('"').ToString();
        }

        private static void Check(bool success) { if (!success) throw new Win32Exception(Marshal.GetLastWin32Error()); }
        [StructLayout(LayoutKind.Sequential)] private struct IoCounters { public ulong ReadOperations, WriteOperations, OtherOperations, ReadBytes, WriteBytes, OtherBytes; }
        [StructLayout(LayoutKind.Sequential)] private struct BasicLimits
        {
            public long ProcessTime, JobTime; public uint LimitFlags; public UIntPtr MinimumWorkingSet, MaximumWorkingSet;
            public uint ActiveProcessLimit; public UIntPtr Affinity; public uint PriorityClass, SchedulingClass;
        }
        [StructLayout(LayoutKind.Sequential)] private struct ExtendedLimits
        { public BasicLimits Basic; public IoCounters Io; public UIntPtr ProcessMemory, JobMemory, PeakProcessMemory, PeakJobMemory; }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] private struct StartupInfo
        {
            public int Size; public string Reserved, Desktop, Title; public uint X, Y, XSize, YSize, XCount, YCount, Fill, Flags;
            public ushort Show, ReservedSize; public IntPtr ReservedBytes, Input, Output, Error;
        }
        [StructLayout(LayoutKind.Sequential)] private struct ProcessInformation { public IntPtr Process, Thread; public uint ProcessId, ThreadId; }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] private static extern IntPtr CreateJobObject(IntPtr attributes, string name);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetInformationJobObject(IntPtr job, int type, ref ExtendedLimits data, uint size);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool QueryInformationJobObject(IntPtr job, int type, IntPtr data, uint size, IntPtr length);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool AssignProcessToJobObject(IntPtr job, IntPtr process);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool TerminateJobObject(IntPtr job, uint code);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetHandleInformation(IntPtr handle, uint mask, uint flags);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true, EntryPoint = "CreateProcessW")]
        private static extern bool CreateProcess(string application, StringBuilder command, IntPtr processAttributes, IntPtr threadAttributes,
            bool inheritHandles, uint flags, IntPtr environment, string directory, ref StartupInfo startup, out ProcessInformation info);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern uint ResumeThread(IntPtr thread);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern uint WaitForSingleObject(IntPtr handle, uint milliseconds);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool GetExitCodeProcess(IntPtr process, out uint code);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool TerminateProcess(IntPtr process, uint code);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CloseHandle(IntPtr handle);
    }
}
