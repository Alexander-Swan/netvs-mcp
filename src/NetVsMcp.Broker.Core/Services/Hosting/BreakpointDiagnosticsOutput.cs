using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Debugging;

namespace NetVsMcp.Broker.Services;

internal sealed record BreakpointDiagnosticsOutput(
    DebuggerStateInfo State,
    int Offset,
    int TotalBreakpoints,
    int? NextOffset,
    IReadOnlyList<BreakpointBindingEvidence> Breakpoints,
    bool ErrorObservationAvailable,
    IReadOnlyList<BreakpointErrorNotificationOutput> ErrorNotifications,
    bool ErrorNotificationsTruncated,
    string Message);

internal sealed record BreakpointErrorNotificationOutput(
    long Sequence,
    long? Generation,
    int? ProcessId,
    string ErrorType,
    string Message,
    bool MessageTruncated,
    uint? RawFlags);
