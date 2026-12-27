using System;
using System.Collections.Generic;
using System.Linq;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

// One value evaluated for real in the breakpoint-hit notification.
internal readonly record struct TracepointEvaluation(string? Value, string? Failure, bool NeedsVisualStudio);

// What the hit notification can evaluate. The observer implements it over Concord; tests fake it.
internal interface ITracepointHitEvaluator
{
    // Side-effect-free: nothing in the program runs or changes. Steady when the expression's type
    // always displays without a call, so later hits may skip the check.
    TracepointCheck Check(string expression, out bool steady);

    TracepointEvaluation Evaluate(string expression);

    string Keyword(string keyword);
}

internal readonly record struct TracepointHitOutcome(bool HandOff, string Message, string? Error);

// Decides, for one hit, whether the collector shows the message or Visual Studio's own tracepoint
// action evaluates it. The notification cannot call into the program, so every expression is
// checked without side effects first: one the check refuses (a call, an increment, an assignment)
// or cannot display goes to VS before anything has run, and VS runs each expression once.
internal static class TracepointHitFlow
{
    internal static TracepointHitOutcome Run(TracepointResultsStore store, TracepointSource source,
        IReadOnlyList<TracepointMessagePart> parts, ITracepointHitEvaluator? evaluator)
    {
        if (evaluator is not null)
        {
            foreach (var part in parts.Where(p => p.Expression && !store.IsSteady(source, p.Text)))
            {
                var route = evaluator.Check(part.Text, out var steady);
                if (route is TracepointCheck.Refused or TracepointCheck.NeedsVisualStudio) return HandOff(store, source);
                if (steady) store.MarkSteady(source, part.Text);
            }
        }

        var needsVisualStudio = false;
        var message = TracepointMessageTemplate.Render(parts,
            text =>
            {
                var result = evaluator!.Evaluate(text);
                needsVisualStudio |= result.NeedsVisualStudio;
                return result.Failure is null ? result.Value! : throw new InvalidOperationException(result.Failure);
            },
            keyword => evaluator!.Keyword(keyword),
            out var error);

        // Every expression passed the side-effect-free check, so the real evaluation changed
        // nothing in the program: this hit can still go to VS without running anything twice.
        return needsVisualStudio ? HandOff(store, source) : new(false, message, error);
    }

    // VS shows every value the collector could show too, so later hits of this tracepoint skip the
    // collector and go straight to VS.
    private static TracepointHitOutcome HandOff(TracepointResultsStore store, TracepointSource source)
    {
        store.LeaveToVisualStudio(source);
        return new(true, string.Empty, null);
    }
}
