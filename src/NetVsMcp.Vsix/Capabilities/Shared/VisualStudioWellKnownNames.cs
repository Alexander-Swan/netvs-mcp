using System;
using System.Collections.Generic;
using Microsoft.VisualStudio;

namespace NetVsMcp.Vsix.Capabilities.Shared;

// Visual Studio shows output panes, tool windows and exception groups under names in its display
// language. Clients and the guide use the English names, so each well-known English name maps to
// the language-independent identifier VS keeps under every display language.
internal static class VisualStudioWellKnownNames
{
    private static readonly Dictionary<string, Guid> OutputPanes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Build"] = VSConstants.OutputWindowPaneGuid.BuildOutputPane_guid,
        ["Build Order"] = VSConstants.OutputWindowPaneGuid.SortedBuildOutputPane_guid,
        ["Debug"] = VSConstants.OutputWindowPaneGuid.DebugPane_guid,
        ["General"] = VSConstants.OutputWindowPaneGuid.GeneralPane_guid,
    };

    private static readonly Dictionary<string, Guid> ToolWindows = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Solution Explorer"] = VSConstants.StandardToolWindows.SolutionExplorer,
        ["Output"] = VSConstants.StandardToolWindows.Output,
        ["Error List"] = VSConstants.StandardToolWindows.ErrorList,
        ["Properties"] = VSConstants.StandardToolWindows.Properties,
        ["Toolbox"] = VSConstants.StandardToolWindows.Toolbox,
        ["Task List"] = VSConstants.StandardToolWindows.TaskList,
        ["Immediate Window"] = VSConstants.StandardToolWindows.Immediate,
        ["Immediate"] = VSConstants.StandardToolWindows.Immediate,
        ["Command Window"] = new Guid(EnvDTE.Constants.vsWindowKindCommandWindow),
        ["Locals"] = VSConstants.StandardToolWindows.Locals,
        ["Autos"] = VSConstants.StandardToolWindows.Autos,
        ["Watch 1"] = VSConstants.StandardToolWindows.Watch,
        ["Watch"] = VSConstants.StandardToolWindows.Watch,
        ["Call Stack"] = VSConstants.StandardToolWindows.CallStack,
        ["Breakpoints"] = VSConstants.StandardToolWindows.Breakpoints,
        ["Threads"] = VSConstants.StandardToolWindows.Threads,
        ["Modules"] = VSConstants.StandardToolWindows.Modules,
        ["Class View"] = VSConstants.StandardToolWindows.ClassView,
        ["Server Explorer"] = VSConstants.StandardToolWindows.ServerExplorer,
        ["Object Browser"] = VSConstants.StandardToolWindows.ObjectBrowser,
        ["Bookmarks"] = VSConstants.StandardToolWindows.Bookmarks,
        ["Document Outline"] = VSConstants.StandardToolWindows.DocumentOutline,
        ["Find Results 1"] = new Guid(EnvDTE.Constants.vsWindowKindFindResults1),
        ["Find Results"] = new Guid(EnvDTE.Constants.vsWindowKindFindResults1),
    };

    // The CLR exception group's English name; under other display languages it is found by content.
    internal const string ClrExceptionGroup = "Common Language Runtime Exceptions";
    internal const string ClrExceptionMarker = "System.NullReferenceException";

    internal static Guid? OutputPane(string? name) =>
        name is not null && OutputPanes.TryGetValue(name.Trim(), out var id) ? id : null;

    internal static Guid? ToolWindow(string? caption) =>
        caption is not null && ToolWindows.TryGetValue(caption.Trim(), out var id) ? id : null;

    // DTE reports a pane or window identifier as "{GUID}" text.
    internal static bool SameId(string? text, Guid? id) =>
        id is not null && Guid.TryParse(text, out var parsed) && parsed == id.Value;
}
