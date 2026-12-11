using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Debugging;
using NetVsMcp.Contracts.Editing;
using NetVsMcp.Contracts.Ide;
using NetVsMcp.Contracts.Testing;

namespace NetVsMcp.Broker.Services;

internal sealed partial class InspectionResponseFormatter
{
    public DocumentReadOutput FormatDocumentRead(DocumentReadResult result) => new(
        result.Document?.Path, result.Text, result.Source, result.StartLine, result.LineCount, result.TotalLines,
        result.Truncated, result.StartColumn, result.NextLine, result.NextColumn);

    public IReadOnlyList<ProcessListEntry> FormatDebuggedProcesses(DebuggedProcessListResult result) =>
        result.Processes.Select(process => new ProcessListEntry(
            process.ProcessId, process.Name, process.UserName, Transport: process.Transport)).ToArray();

    public IReadOnlyList<ProcessListEntry> FormatLocalProcesses(LocalProcessListResult result) =>
        result.Processes.Select(process => new ProcessListEntry(
            process.ProcessId, process.Name, process.UserName,
            IsBeingDebugged: process.IsBeingDebugged ? true : null)).ToArray();

    public IReadOnlyList<WindowListEntry> FormatWindows(WindowListResult result, bool includeObjectKind) =>
        result.Windows.Select(window => new WindowListEntry(
            window.Caption, window.Kind, includeObjectKind ? window.ObjectKind : null,
            window.IsActive ? true : null, window.IsVisible ? null : false)).ToArray();

    public TestResultPageOutput FormatTestResultPage(TestResultPage page)
    {
        if (page.Outcome is "running" or "cancelRequested")
        {
            return new TestResultPageOutput(page.Outcome);
        }

        var results = page.Results.Select(row => new TestResultOutput(
            row.Name, row.Outcome, row.Duration, row.Message, row.TestId, row.StackTrace,
            row.EvidenceTruncated ? true : null)).ToArray();

        return new TestResultPageOutput(
            results.Length == 0 && page.Outcome != "completed" ? page.Outcome : null,
            results, page.NextOffset, page.ResultsTruncated ? true : null);
    }
}
