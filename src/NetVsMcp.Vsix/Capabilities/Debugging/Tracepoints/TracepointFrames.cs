using System;
using System.Collections.Generic;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

internal readonly record struct TracedMethod(Guid Module, int Token);

// With several threads the debugger can report a hit when its thread has already run a little further, for example into
// a method that the traced line calls. The names in the message exist only in the traced method, which is then further
// down the stack.
internal static class TracepointFrames
{
    internal const string LeftMethod =
        "The thread had already left the traced method when the debugger reported this hit, so its values are gone.";

    // The nearest frame of the traced method, or -1. A null is a frame without managed code.
    internal static int Find(IReadOnlyList<TracedMethod?> frames, TracedMethod traced)
    {
        for (var i = 0; i < frames.Count; i++)
        {
            if (frames[i] == traced) return i;
        }

        return -1;
    }
}
