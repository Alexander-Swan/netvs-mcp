using Xunit.v3;

namespace NetVsMcp.E2E.Infrastructure.Running;

/// <summary>
/// The test uses a name or message that Visual Studio shows in its display language: breakpoint names, tool windows,
/// dialogs, output panes, build and debugger messages. These tests are the full run for every language but English.
/// </summary>
/// <remarks>Run them with NETVSMCP_E2E_LCID and the filter "Language=dependent".</remarks>
[AttributeUsage(AttributeTargets.Method)]
public sealed class DependsOnLanguageAttribute : Attribute, ITraitAttribute
{
    public IReadOnlyCollection<KeyValuePair<string, string>> GetTraits() => [new("Language", "dependent")];
}
