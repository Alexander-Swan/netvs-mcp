using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Tracepoints;

// How the side-effect-free check routes one expression of a tracepoint message.
internal enum TracepointCheck
{
    // The collector can show it.
    Show,
    // Refused because evaluating it runs code or changes state. The check ran nothing, and the
    // notification cannot make a real call, so Visual Studio evaluates the message and runs it once.
    Refused,
    // Its display needs a call the notification cannot make: Visual Studio evaluates the message.
    NeedsVisualStudio,
    // A compile error, which VS's evaluation would report the same way.
    KeepError,
}

// Decides whether a value evaluated in the breakpoint-hit notification needs Visual Studio's
// own evaluation. In that notification the debugger cannot call methods in the program; it
// only simulates simple ones. A wrong "needs a real call" answer only costs speed: VS then
// evaluates the hit itself and produces the same text.
internal static class TracepointValueFallback
{
    // Compiler diagnostics such as "error CS0103: ..." or "error BC30451: ...". The code prefix
    // is not localized. These fail the same way in VS's evaluation, so they are kept as errors.
    private static readonly Regex CompileError = new(@"^error [A-Z]{2,}\d{4,}:", RegexOptions.CultureInvariant);

    // A displayed value that is only "{Type}". This is what the debugger shows when the type's
    // display needs a call it could not make, but also for a type with no display of its own.
    // A value declared as one type and holding another reports its type as "object {Runtime.Type}"
    // and shows only "{Runtime.Type}".
    internal static bool IsTypeNameOnly(string? value, string? type)
    {
        if (string.IsNullOrEmpty(type) || value is null) return false;
        if (value == "{" + type + "}") return true;
        var start = type!.IndexOf(" {", StringComparison.Ordinal);
        return start > 0 && type.EndsWith("}", StringComparison.Ordinal) && value == type.Substring(start + 1);
    }

    // A braced display such as "{Mut#3}" of a type that is not steady comes from the value's own ToString. In the
    // notification the debugger only simulates that call: state it changes is not kept and the text can differ from a
    // real call's, so VS evaluates the message and runs ToString once, as the program would.
    internal static bool IsCalledDisplay(string? value, string? type) =>
        value is { Length: >= 2 } && value[0] == '{' && value[value.Length - 1] == '}' &&
        !string.IsNullOrEmpty(type) && !IsSteadyType(type);

    // Any failure other than a compile error may be a call the notification could not make. A hit whose method the thread
    // has left keeps its error: Visual Studio could not find the values either, and later hits are not affected.
    internal static bool MayNeedRealCall(string failure) =>
        failure != TracepointFrames.LeftMethod && !CompileError.IsMatch(failure);

    // Routes one expression from its side-effect-free result. A "{Type}" value goes to VS: telling a
    // type without a display of its own apart would need a call, and VS shows the same text for it.
    internal static TracepointCheck Classify(string? value, string? type, string? failure, bool refusedForSideEffect) =>
        failure is not null
            ? refusedForSideEffect ? TracepointCheck.Refused
            : MayNeedRealCall(failure) ? TracepointCheck.NeedsVisualStudio : TracepointCheck.KeepError
            : IsTypeNameOnly(value, type) || IsCalledDisplay(value, type) ? TracepointCheck.NeedsVisualStudio : TracepointCheck.Show;

    // Declared types that only ever hold values of that type and display without a call: an
    // expression of such a type keeps its route on every hit. Classes are left out, because a
    // derived value may need a call, and so is object.
    private static readonly HashSet<string> SteadyTypes = new(StringComparer.Ordinal)
    {
        "bool", "char", "string", "byte", "sbyte", "short", "ushort", "int", "uint", "long", "ulong", "float", "double", "decimal",
        "nint", "nuint", "System.DateTime", "System.TimeSpan", "System.Guid",
        "Boolean", "Char", "String", "Byte", "SByte", "Short", "UShort", "Integer", "UInteger", "Long", "ULong", "Single", "Double",
        "Decimal", "Date",
    };

    internal static bool IsSteadyType(string? type)
    {
        if (string.IsNullOrEmpty(type) || type!.IndexOf('{') >= 0) return false;
        var name = type.Trim();
        while (true)
        {
            if (name.EndsWith("?", StringComparison.Ordinal)) name = name.Substring(0, name.Length - 1);
            else if (name.EndsWith("]", StringComparison.Ordinal) && name.LastIndexOf('[') > 0 && name.Substring(name.LastIndexOf('[')).Trim('[', ']', ',').Length == 0)
                name = name.Substring(0, name.LastIndexOf('['));
            else if (name.EndsWith(")", StringComparison.Ordinal) && name.LastIndexOf('(') > 0 && name.Substring(name.LastIndexOf('(')).Trim('(', ')', ',').Length == 0)
                name = name.Substring(0, name.LastIndexOf('('));
            else break;
        }

        return SteadyTypes.Contains(name);
    }

    // Whether a value the collector evaluated for real still needs VS: a failure other than a
    // compile error, or a "{Type}" display. Such a hit passed the side-effect-free check, so it
    // has changed nothing and VS can evaluate it.
    internal static bool NeedsVisualStudioAfterRun(string? value, string? type, string? failure) =>
        failure is not null ? MayNeedRealCall(failure) : IsTypeNameOnly(value, type) || IsCalledDisplay(value, type);
}
