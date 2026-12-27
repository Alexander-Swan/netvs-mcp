using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.Debugger;
using Microsoft.VisualStudio.Debugger.Breakpoints;
using Microsoft.VisualStudio.Debugger.CallStack;
using Microsoft.VisualStudio.Debugger.ComponentInterfaces;
using Microsoft.VisualStudio.Debugger.Evaluation;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

// The debugger constructs this independently of the package. All DTE configuration is snapshotted
// on the UI thread; callbacks only use Concord and immutable source metadata.
public sealed class TracepointConcordObserver : IDkmBoundBreakpointHitNotification, IDkmProcessCreateNotification
{
    public void OnProcessCreate(DkmProcess process, DkmWorkList workList, DkmEventDescriptor eventDescriptor) =>
        TracepointCollectionBridge.Current?.Store.SetStatus(TracepointResultsStore.Collecting);

    public void OnBoundBreakpointHit(DkmBoundBreakpoint breakpoint, DkmThread thread, bool hasException,
        DkmEventDescriptorS eventDescriptor)
    {
        try { HandleHit(breakpoint, thread, eventDescriptor); }
        catch (Exception ex)
        {
            // Observer failures must never escape into the debugger's event dispatcher.
            System.Diagnostics.Trace.WriteLine("NetVsMcp: tracepoint collection failed: " + ex.Message);
            TracepointCollectionBridge.Current?.Store.ReportHitFailure(ex.Message);
        }
    }

    private static void HandleHit(DkmBoundBreakpoint breakpoint, DkmThread thread, DkmEventDescriptorS eventDescriptor)
    {
        var subscription = TracepointCollectionBridge.Current;
        var position = breakpoint.SourcePosition;
        if (subscription is null || position is null) return;
        var source = subscription.Store.FindSource(position.DocumentName, position.TextSpan.StartLine);
        if (source is null) return;
        // Claim the action before doing any evaluations. Never fall back to VS's action afterward:
        // a getter or function may have executed even when its evaluation eventually reports an error.
        eventDescriptor.Suppress();
        subscription.Store.SetStatus(TracepointResultsStore.Collecting);
        var generation = subscription.Generation();
        string message;
        string? error = null;
        try
        {
            var parts = TracepointMessageTemplate.Parse(source.Message);
            using var evaluator = parts.Any(p => p.Expression || p.Keyword) ? new HitEvaluator(breakpoint, thread, position.DocumentName) : null;
            message = TracepointMessageTemplate.Render(parts, text => evaluator!.Evaluate(text), keyword => evaluator!.Keyword(keyword), out error);
        }
        catch (Exception ex)
        {
            error = ex.Message;
            message = "<error: " + error + ">";
        }
        int? processId = thread.Process.LivePart?.Id;
        uint? threadId = thread.SystemPart is null ? null : unchecked((uint)thread.SystemPart.Id);
        subscription.Store.Capture(source, message, generation, processId, threadId, error);
        try
        {
            DkmUserMessage.Create(thread.Process.Connection, thread.Process, DkmUserMessageOutputKind.UnfilteredOutputWindowMessage,
                message + Environment.NewLine, 0, 0).Post();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Trace.WriteLine("NetVsMcp: tracepoint output unavailable: " + ex.Message);
        }
    }

    // A message value is always an expression. Without TreatAsExpression, VB reads "{name}" as a
    // statement (a call of name) and fails with BC30454 "Expression is not a method".
    internal const DkmEvaluationFlags ValueFlags = DkmEvaluationFlags.TreatAsExpression;

    private sealed class HitEvaluator : IDisposable
    {
        // The compiler of each source file, so a hit whose tracepoint is removed meanwhile can still be evaluated.
        private static readonly ConcurrentDictionary<string, DkmCompilerId> Compilers = new(StringComparer.OrdinalIgnoreCase);

        private readonly DkmThread thread;
        private readonly DkmStackWalkFrame frame;
        private readonly DkmInspectionSession session;
        private readonly DkmInspectionContext context;
        private readonly DkmLanguage language;
        private string[]? stack;

        internal HitEvaluator(DkmBoundBreakpoint breakpoint, DkmThread thread, string documentName)
        {
            this.thread = thread;
            frame = thread.GetTopStackFrame();
            language = DkmLanguage.Create(string.Empty, Compiler(breakpoint, documentName));
            session = DkmInspectionSession.Create(thread.Process, null);
            try
            {
                context = DkmInspectionContext.Create(session, frame.RuntimeInstance ?? throw new InvalidOperationException("The tracepoint frame cannot be inspected."), thread, 2000,
                    ValueFlags, DkmFuncEvalFlags.None, 10, language, null);
            }
            catch { session.Close(); throw; }
        }

        private static DkmCompilerId Compiler(DkmBoundBreakpoint breakpoint, string documentName)
        {
            try { return Compilers[documentName] = breakpoint.PendingBreakpoint.CompilerId; }
            catch (ObjectDisposedException) when (Compilers.ContainsKey(documentName)) { return Compilers[documentName]; }
        }

        internal string Evaluate(string text)
        {
            var expression = DkmLanguageExpression.Create(language, ValueFlags, text, null);
            try
            {
                string? value = null, failure = null;
                var work = DkmWorkList.Create(null);
                context.EvaluateExpression(work, expression, frame, result =>
                {
                    try
                    {
                        if (result.ResultObject is DkmSuccessEvaluationResult success)
                        {
                            value = success.Value;
                            // The display of a long string is shortened; a message records it in full.
                            if ((success.Flags & DkmEvaluationResultFlags.RawString) != 0 && TracepointStringDisplay.IsShortened(value))
                            {
                                try
                                {
                                    value = TracepointStringDisplay.Format(success.GetUnderlyingString(),
                                        language.Id.LanguageId == TracepointStringDisplay.VisualBasicLanguageId);
                                }
                                catch (DkmException) { /* keep the shortened display */ }
                            }
                        }
                        else failure = (result.ResultObject as DkmFailedEvaluationResult)?.ErrorMessage ??
                            "Expression evaluation failed (0x" + result.ErrorCode.ToString("X8", CultureInfo.InvariantCulture) + ").";
                    }
                    finally { result.ResultObject?.Close(); }
                });
                work.Execute();
                if (failure is not null || value is null) throw new InvalidOperationException(failure ?? "Expression evaluation did not complete.");
                return value;
            }
            finally { expression.Close(); }
        }

        private string FrameName(DkmStackWalkFrame target)
        {
            string? name = null;
            var work = DkmWorkList.Create(null);
            context.GetFrameName(work, target, DkmVariableInfoFlags.Names, result => name = result.FrameName);
            work.Execute();
            return name ?? "<unavailable>";
        }

        private string[] Stack()
        {
            if (stack is not null) return stack;
            var walker = DkmStackWalkContext.Create(thread, null, null);
            try
            {
                var names = new System.Collections.Generic.List<string>();
                bool end;
                do
                {
                    var frames = walker.RuntimeWalkNextFrames(32, out end);
                    foreach (var item in frames) names.Add(FrameName(item));
                    if (frames.Length == 0) break;
                } while (!end);
                return stack = names.ToArray();
            }
            finally { walker.Close(); }
        }

        internal string Keyword(string keyword)
        {
            switch (keyword)
            {
                case "$PID": return thread.Process.LivePart?.Id.ToString(CultureInfo.InvariantCulture) ?? "<unavailable>";
                case "$TID": return thread.SystemPart is null ? "<unavailable>" : unchecked((uint)thread.SystemPart.Id).ToString(CultureInfo.InvariantCulture);
                case "$PNAME": return Path.GetFileName(thread.Process.Path);
                case "$TICK": return unchecked((uint)Environment.TickCount).ToString(CultureInfo.InvariantCulture);
                case "$ADDRESS":
                    var instruction = frame.InstructionAddress?.CPUInstructionPart;
                    return instruction is null ? "<unavailable>" : "0x" + instruction.InstructionPointer.ToString("X", CultureInfo.InvariantCulture);
                case "$FUNCTION": return FrameName(frame);
                case "$CALLER": return Stack().Skip(1).FirstOrDefault() ?? "<unavailable>";
                case "$CALLSTACK": return string.Join(Environment.NewLine, Stack());
                case "$TNAME":
                    string? name = null;
                    var work = DkmWorkList.Create(null);
                    (frame.RuntimeInstance ?? throw new InvalidOperationException("Thread name unavailable.")).GetThreadName(work, thread, result => name = result.Name);
                    work.Execute();
                    return name ?? string.Empty;
                default: return keyword;
            }
        }

        public void Dispose() => session.Close();
    }

}
