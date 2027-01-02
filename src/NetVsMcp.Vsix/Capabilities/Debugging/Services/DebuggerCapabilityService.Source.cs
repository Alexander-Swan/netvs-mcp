using System.Linq;
using Microsoft.VisualStudio.Debugger;
using Microsoft.VisualStudio.Debugger.Clr;
using Microsoft.VisualStudio.Debugger.Symbols;
using Microsoft.VisualStudio.Shell;
using CallStackFrameInfo = NetVsMcp.Vsix.Capabilities.Debugging.Models.CallStackFrameInfo;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Services;

internal sealed partial class DebuggerCapabilityService
{
    private static (string File, int Line, int Column)? ReadThreadSourcePosition(int? processId, int? threadId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var source = ReadThreadSource(processId, threadId);
        return source is null || string.IsNullOrWhiteSpace(source.DocumentName) ? null :
            (source.DocumentName, checked((int)source.TextSpan.StartLine), checked((int)source.TextSpan.StartColumn));
    }

    /// <summary>
    /// EnvDTE frames have a line only. The debug engine knows the column of the statement the thread's top frame is at;
    /// the column of a caller stays 0.
    /// </summary>
    private static CallStackFrameInfo WithTopFrameColumn(CallStackFrameInfo top, int? processId, int threadId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (top.File is null || top.Line <= 0) return top;
        try
        {
            return ReadManagedSource(processId, threadId) is { } source && source.TextSpan.StartLine == top.Line &&
                string.Equals(System.IO.Path.GetFileName(source.DocumentName), System.IO.Path.GetFileName(top.File), System.StringComparison.OrdinalIgnoreCase)
                    ? top.WithColumn(checked((int)source.TextSpan.StartColumn))
                    : top;
        }
        catch (System.Exception ex) when (ex is not System.OutOfMemoryException)
        {
            // Optional evidence must not prevent reading a debugger's call stack.
            System.Diagnostics.Trace.WriteLine("NetVsMcp: statement column unavailable: " + ex.Message);
            return top;
        }
    }

    /// <summary>
    /// .NET frames only. C++ has no columns, and Visual Studio crashed in CppDebug.dll on stopping a C++ program whose
    /// frames had been read here.
    /// </summary>
    private static DkmSourcePosition? ReadManagedSource(int? processId, int threadId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var frame = FindManagedProcess(processId)?.GetThreads().SingleOrDefault(t => t.SystemPart?.Id == threadId)?.GetTopStackFrame();
        return frame?.InstructionAddress is DkmClrInstructionAddress
            ? frame.GetInstructionSymbol()?.GetSourcePosition(DkmSourcePositionFlags.None, null, out _)
            : null;
    }

    private static DkmProcess? FindManagedProcess(int? processId)
    {
        if (processId is null) return null;
        var process = DkmProcess.GetProcesses().SingleOrDefault(p => !p.IsUnloaded && p.LivePart?.Id == processId);
        return process is not null && process.GetRuntimeInstances().OfType<DkmClrRuntimeInstance>().Any() ? process : null;
    }

    private static int? ProcessIdOf(EnvDTE.Thread thread)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try { return thread.Program?.Process?.ProcessID is > 0 and var id ? id : null; }
        catch (System.Exception ex) when (ex is System.Runtime.InteropServices.COMException or System.NotSupportedException or System.NotImplementedException) { return null; }
    }

    private static DkmSourcePosition? ReadThreadSource(int? processId, int? threadId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (processId is null || threadId is null) return null;
        var process = DkmProcess.GetProcesses().SingleOrDefault(p => !p.IsUnloaded && p.LivePart?.Id == processId);
        var thread = process?.GetThreads().SingleOrDefault(t => t.SystemPart?.Id == threadId);
        var frame = thread?.GetTopStackFrame();
        return frame?.GetInstructionSymbol()?.GetSourcePosition(DkmSourcePositionFlags.None, null, out _);
    }
}
