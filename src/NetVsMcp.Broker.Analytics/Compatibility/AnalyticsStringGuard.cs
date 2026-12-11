using System.Diagnostics.CodeAnalysis;

namespace NetVsMcp.Broker.Analytics;

// Framework reference assemblies lack nullable annotations on the built-in string guards.
internal static class AnalyticsStringGuard
{
    public static bool IsNullOrEmpty([NotNullWhen(false)] string? value) => string.IsNullOrEmpty(value);
    public static bool IsNullOrWhiteSpace([NotNullWhen(false)] string? value) => string.IsNullOrWhiteSpace(value);
}
