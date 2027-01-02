using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.Debugger;
using Microsoft.VisualStudio.Debugger.CallStack;
using Microsoft.VisualStudio.Debugger.Clr;
using Microsoft.VisualStudio.Debugger.Evaluation;
using Microsoft.VisualStudio.Debugger.ParallelTasks;
using Microsoft.VisualStudio.Debugger.Symbols;
using Microsoft.VisualStudio.Shell;
using CallStackFrameInfo = NetVsMcp.Vsix.Capabilities.Debugging.Models.CallStackFrameInfo;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Services;

internal sealed partial class DebuggerCapabilityService
{
    private const int MaxFramesToResumedMethod = 100;
    private const int MaxAwaitingMethods = 50;

    /// <summary>
    /// The methods that wait for the one the thread resumed after an await, nearest first. They are not on the stack of
    /// the thread. Null when the thread resumed none, or none waits for it.
    /// </summary>
    private static IReadOnlyCollection<CallStackFrameInfo>? ReadAwaitingMethods(EnvDTE.StackFrames frames, int? processId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            // Never touch the frames of a C++ program: see ReadManagedSource.
            if (FindManagedProcess(processId) is null) return null;
            return FindResumedMethod(frames) is { } resumed && ReadAwaitingMethods(resumed) is { Count: > 0 } methods ? methods : null;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            // Optional evidence must not prevent reading a debugger's call stack.
            System.Diagnostics.Trace.WriteLine("NetVsMcp: awaiting methods unavailable: " + ex.Message);
            return null;
        }
    }

    /// <summary>The .NET frame directly above the first "[Resuming Async Method]".</summary>
    private static DkmStackFrame? FindResumedMethod(EnvDTE.StackFrames frames)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        DkmStackFrame? above = null;
        foreach (EnvDTE.StackFrame item in frames.Cast<EnvDTE.StackFrame>().Take(MaxFramesToResumedMethod))
        {
            if (DkmStackFrame.ExtractFromDTEObject(item) is not { } frame) return null;
            if ((frame.Flags & DkmStackWalkFrameFlags.AsyncContinuationAnnotatedFrame) != 0) return above;
            if (frame.InstructionAddress is DkmClrInstructionAddress) above = frame;
        }
        return null;
    }

    private static List<CallStackFrameInfo> ReadAwaitingMethods(DkmStackFrame resumed)
    {
        var session = DkmInspectionSession.Create(resumed.Process, null);
        try
        {
            var context = DkmAsyncStackWalkContext.Create(session, DkmTaskProviderId.TPL, resumed, resumed, null, null, null,
                resumed.RuntimeInstance!, false, null);
            DkmStackWalkFrame[] frames = [];
            var work = DkmWorkList.Create(null);
            context.GetAsyncCallStack(work, resumed.Thread, result =>
            {
                if (result.ErrorCode == 0) frames = result.Frames;
                else System.Diagnostics.Trace.WriteLine($"NetVsMcp: awaiting methods unavailable: 0x{result.ErrorCode:X8}");
            });
            work.Execute();

            return frames
                .Where(frame => frame.InstructionAddress is DkmClrInstructionAddress && (frame.Flags & DkmStackWalkFrameFlags.NonuserCode) == 0)
                .Take(MaxAwaitingMethods)
                .Select(frame => Describe(session, resumed, frame))
                .ToList();
        }
        finally { session.Close(); }
    }

    private static CallStackFrameInfo Describe(DkmInspectionSession session, DkmStackFrame resumed, DkmStackWalkFrame frame)
    {
        string? name = null;
        var language = DkmLanguage.Create(string.Empty, resumed.CompilerId);
        var context = DkmInspectionContext.Create(session, frame.RuntimeInstance!, frame.Thread, 2000, DkmEvaluationFlags.NoSideEffects,
            DkmFuncEvalFlags.None, 10, language, null);
        var work = DkmWorkList.Create(null);
        context.GetFrameName(work, frame, DkmVariableInfoFlags.None, result => name = result.FrameName);
        work.Execute();
        var source = frame.GetInstructionSymbol()?.GetSourcePosition(DkmSourcePositionFlags.None, null, out _);
        return source is null || string.IsNullOrWhiteSpace(source.DocumentName)
            ? new CallStackFrameInfo(name, null, 0, 0)
            : new CallStackFrameInfo(name, source.DocumentName, source.TextSpan.StartLine, source.TextSpan.StartColumn);
    }
}
