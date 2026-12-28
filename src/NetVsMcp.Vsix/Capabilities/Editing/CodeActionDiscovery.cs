using System.Collections.Generic;
using Microsoft.CodeAnalysis.CodeActions;
using Microsoft.CodeAnalysis.Text;

namespace NetVsMcp.Vsix.Capabilities.Editing;

internal static class CodeActionDiscovery
{
    public static bool Intersects(TextSpan diagnostic, TextSpan selection) => selection.IsEmpty
        ? diagnostic.Contains(selection.Start) || diagnostic.IsEmpty && diagnostic.Start == selection.Start
        : diagnostic.IntersectsWith(selection);

    public const string TitleSeparator = " > ";

    // Leaves carry the titles of their parent groups, as the lightbulb's submenus show them: nested titles such as
    // "and update call sites directly" repeat under several parents and mean nothing alone.
    public static IReadOnlyList<(CodeAction Action, string Title)> Flatten(IEnumerable<CodeAction> actions, out bool truncated)
    {
        var leaves = new List<(CodeAction, string)>();
        var limited = false;
        void Visit(CodeAction action, string? parentTitle, int depth)
        {
            if (depth > 8 || leaves.Count >= 100) { limited = true; return; }
            if (action is CodeActionWithOptions) return; // Requires interactive options, not a prepared solution.
            var title = parentTitle is null ? action.Title : parentTitle + TitleSeparator + action.Title;
            if (action.NestedActions.IsDefaultOrEmpty) leaves.Add((action, title));
            else foreach (var child in action.NestedActions) Visit(child, title, depth + 1);
        }
        foreach (var action in actions) Visit(action, null, 0);
        truncated = limited;
        return leaves;
    }
}
