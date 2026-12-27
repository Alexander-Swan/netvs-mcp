using System;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Shared;

namespace NetVsMcp.Vsix.Capabilities.Debugging.Services;

internal sealed partial class DebuggerCapabilityService
{
    // debug_restart starts the startup project, which is another program than the one an attached session or a
    // debugged test runs.
    private bool startedByAttaching;

    /// <summary>Tells whether Test Explorer debugs a test. Its session starts after the request was accepted.</summary>
    internal Func<bool>? IsDebuggingExplorerTest { get; set; }

    /// <summary>Attaches, and remembers it when that starts the debug session.</summary>
    internal void StartByAttaching(Action attach)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var startsSession = eventDebugger?.CurrentMode == dbgDebugMode.dbgDesignMode;
        if (startsSession) startedByAttaching = true;
        try
        {
            attach();
        }
        catch when (startsSession)
        {
            startedByAttaching = false;
            throw;
        }
    }

    private void EnsureRestartRunsTheSameProgram()
    {
        if (IsDebuggingExplorerTest?.Invoke() == true)
            throw new InvalidDebuggerStateException(
                "This session debugs a test, and debug_restart would start the startup project instead. Nothing was stopped. " +
                "Call debug_stop, then test_debug again.");
        if (startedByAttaching)
            throw new InvalidDebuggerStateException(
                "This session was attached to a running process, and debug_restart would start the startup project instead. " +
                "Nothing was stopped. Use debug_stop, then debug_attach or test_debug again, or debug_start for the startup project.");
    }
}
