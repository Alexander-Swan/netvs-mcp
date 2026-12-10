using NetVsMcp.Contracts;

namespace NetVsMcp.Broker.Services;

internal interface IInspectionResponseFormatter
{
    BreakpointDiagnosticsOutput FormatBreakpointDiagnostics(BreakpointDiagnosticsResult result);

    DocumentReadOutput FormatDocumentRead(DocumentReadResult result);
    IReadOnlyList<ProcessListEntry> FormatDebuggedProcesses(DebuggedProcessListResult result);
    IReadOnlyList<ProcessListEntry> FormatLocalProcesses(LocalProcessListResult result);
    IReadOnlyList<WindowListEntry> FormatWindows(WindowListResult result, bool includeObjectKind);
    TestResultPageOutput FormatTestResultPage(TestResultPage page);

    ToolResponse<T> Format<T>(ToolResponse<T> response, bool includeContext, string? solutionPath = null);
}
