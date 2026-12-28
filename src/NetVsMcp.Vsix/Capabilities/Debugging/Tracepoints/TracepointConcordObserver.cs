using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.Debugger;
using Microsoft.VisualStudio.Debugger.Breakpoints;
using Microsoft.VisualStudio.Debugger.CallStack;
using Microsoft.VisualStudio.Debugger.Clr;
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
        subscription.Store.SetStatus(TracepointResultsStore.Collecting);
        var generation = subscription.Generation();
        int? processId = thread.Process.LivePart?.Id;
        uint? threadId = thread.SystemPart is null ? null : unchecked((uint)thread.SystemPart.Id);
        if (subscription.Store.IsLeftToVisualStudio(source))
        {
            // An earlier hit of this exact tracepoint needed VS's evaluation. VS shows every value
            // the collector could show too, so later hits skip the collector and go straight to VS.
            subscription.Store.ExpectVisualStudioMessage(source, generation, processId, threadId);
            return;
        }
        string message;
        string? error;
        try
        {
            // This notification cannot run program code: the debugger only simulates simple methods
            // here. TracepointHitFlow leaves a hit that needs a real call to VS's own action, which
            // evaluates the message after the stop, before anything in it has run.
            var parts = TracepointMessageTemplate.Parse(source.Message);
            using var evaluator = parts.Any(p => p.Expression || p.Keyword) ? new HitEvaluator(breakpoint, thread, position.DocumentName) : null;
            var outcome = TracepointHitFlow.Run(subscription.Store, source, parts, evaluator);
            if (outcome.HandOff)
            {
                // VS prints its own text to the Output window and reports it as a debug message event.
                subscription.Store.ExpectVisualStudioMessage(source, generation, processId, threadId);
                return;
            }
            message = outcome.Message;
            error = outcome.Error;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            message = "<error: " + error + ">";
        }
        eventDescriptor.Suppress();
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
    internal static DkmEvaluationFlags EvaluationFlags(bool sideEffectFree) =>
        DkmEvaluationFlags.TreatAsExpression | (sideEffectFree ? DkmEvaluationFlags.NoSideEffects : DkmEvaluationFlags.None);

    private sealed class HitEvaluator : ITracepointHitEvaluator, IDisposable
    {
        // The compiler of each source file, so a hit whose tracepoint is removed meanwhile can still be evaluated.
        private static readonly ConcurrentDictionary<string, DkmCompilerId> Compilers = new(StringComparer.OrdinalIgnoreCase);

        private readonly DkmThread thread;
        private readonly DkmStackWalkFrame frame;
        private readonly int depth;
        private readonly bool leftMethod;
        private readonly DkmInspectionSession session;
        private readonly DkmLanguage language;
        private DkmInspectionContext? checkContext;
        private DkmInspectionContext? realContext;
        private string[]? stack;

        internal HitEvaluator(DkmBoundBreakpoint breakpoint, DkmThread thread, string documentName)
        {
            this.thread = thread;
            frame = thread.GetTopStackFrame();
            if (Method((breakpoint.Target as DkmRuntimeInstructionBreakpoint)?.InstructionAddress) is { } traced &&
                Method(frame.InstructionAddress) != traced)
            {
                var frames = Walk(thread);
                depth = TracepointFrames.Find(frames.Select(item => Method(item.InstructionAddress)).ToArray(), traced);
                leftMethod = depth < 0;
                if (leftMethod) depth = 0;
                else frame = frames[depth];
            }

            if (frame.RuntimeInstance is null) throw new InvalidOperationException("The tracepoint frame cannot be inspected.");
            language = DkmLanguage.Create(string.Empty, Compiler(breakpoint, documentName));
            session = DkmInspectionSession.Create(thread.Process, null);
        }

        private static DkmCompilerId Compiler(DkmBoundBreakpoint breakpoint, string documentName)
        {
            try { return Compilers[documentName] = breakpoint.PendingBreakpoint.CompilerId; }
            catch (ObjectDisposedException) when (Compilers.ContainsKey(documentName)) { return Compilers[documentName]; }
        }

        private static TracedMethod? Method(DkmInstructionAddress? address) =>
            address is DkmClrInstructionAddress clr ? new(clr.ModuleInstance.Mvid, clr.MethodId.Token) : null;

        private static DkmStackWalkFrame[] Walk(DkmThread thread)
        {
            var walker = DkmStackWalkContext.Create(thread, null, null);
            try
            {
                var all = new System.Collections.Generic.List<DkmStackWalkFrame>();
                bool end;
                do
                {
                    var frames = walker.RuntimeWalkNextFrames(32, out end);
                    all.AddRange(frames);
                    if (frames.Length == 0) break;
                } while (!end);
                return all.ToArray();
            }
            finally { walker.Close(); }
        }

        // Side-effect-free classification. The debugger refuses an increment, assignment or call
        // instead of running it, and simulates other writes without keeping them, so a checked
        // value can differ from the program's: it only decides the route and is never shown.
        public TracepointCheck Check(string text, out bool steady)
        {
            var result = EvaluateOnce(text, sideEffectFree: true);
            var check = TracepointValueFallback.Classify(result.Value, result.Type, result.Failure, result.Refused);
            steady = check == TracepointCheck.Show && TracepointValueFallback.IsSteadyType(result.Type);
            return check;
        }

        // The value shown for the hit.
        public TracepointEvaluation Evaluate(string text)
        {
            var result = EvaluateOnce(text, sideEffectFree: false);
            return new(result.Value, result.Failure, TracepointValueFallback.NeedsVisualStudioAfterRun(result.Value, result.Type, result.Failure));
        }

        private DkmInspectionContext Context(bool sideEffectFree)
        {
            ref var context = ref sideEffectFree ? ref checkContext : ref realContext;
            return context ??= DkmInspectionContext.Create(session, frame.RuntimeInstance!, thread, 2000,
                EvaluationFlags(sideEffectFree), DkmFuncEvalFlags.None, 10, language, null);
        }

        private (string? Value, string? Type, string? Failure, bool Refused) EvaluateOnce(string text, bool sideEffectFree)
        {
            if (leftMethod) return (null, null, TracepointFrames.LeftMethod, false);
            var context = Context(sideEffectFree);
            var expression = DkmLanguageExpression.Create(language, EvaluationFlags(sideEffectFree), text, null);
            try
            {
                string? value = null, type = null, failure = null;
                var refused = false;
                var work = DkmWorkList.Create(null);
                context.EvaluateExpression(work, expression, frame, result =>
                {
                    try
                    {
                        if (result.ResultObject is DkmSuccessEvaluationResult success)
                        {
                            value = success.Value;
                            type = success.Type;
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
                        else if (result.ResultObject is DkmFailedEvaluationResult failed)
                        {
                            failure = failed.ErrorMessage ??
                                "Expression evaluation failed (0x" + result.ErrorCode.ToString("X8", CultureInfo.InvariantCulture) + ").";
                            // The side-effect-free check marks a refused increment, assignment or call
                            // this way, in every display language.
                            refused = (failed.Flags & DkmEvaluationResultFlags.SideEffect) != 0;
                        }
                        else failure = "Expression evaluation failed (0x" + result.ErrorCode.ToString("X8", CultureInfo.InvariantCulture) + ").";
                    }
                    finally { result.ResultObject?.Close(); }
                });
                work.Execute();
                return value is null && failure is null ? (null, null, "Expression evaluation did not complete.", false) : (value, type, failure, refused);
            }
            finally { expression.Close(); }
        }

        private string FrameName(DkmStackWalkFrame target)
        {
            string? name = null;
            var work = DkmWorkList.Create(null);
            Context(sideEffectFree: true).GetFrameName(work, target, DkmVariableInfoFlags.Names, result => name = result.FrameName);
            work.Execute();
            return name ?? "<unavailable>";
        }

        private string[] Stack() => stack ??= Walk(thread).Skip(depth).Select(FrameName).ToArray();

        public string Keyword(string keyword)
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
