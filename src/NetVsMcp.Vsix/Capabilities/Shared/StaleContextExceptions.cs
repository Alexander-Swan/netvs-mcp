using System;

namespace NetVsMcp.Vsix.Capabilities.Shared;

internal sealed class StaleDebugContextException(string message) : InvalidOperationException(message);
internal sealed class StaleActionException(string message) : InvalidOperationException(message);
internal sealed class HistoryUnavailableException(string message) : InvalidOperationException(message);
internal sealed class InspectionUnavailableException(string message) : InvalidOperationException(message);

/// <summary>The request is valid but VS is not in the state it needs (for example, the debugger is not paused).</summary>
internal sealed class InvalidDebuggerStateException(string message) : InvalidOperationException(message);
