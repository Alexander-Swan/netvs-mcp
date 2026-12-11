using System.Diagnostics.CodeAnalysis;

namespace System;

// Framework reference assemblies lack nullable annotations on the built-in string guards.
internal static class StringGuard
{
    public static bool IsNullOrEmpty([NotNullWhen(false)] string? value) => string.IsNullOrEmpty(value);
    public static bool IsNullOrWhiteSpace([NotNullWhen(false)] string? value) => string.IsNullOrWhiteSpace(value);
}
