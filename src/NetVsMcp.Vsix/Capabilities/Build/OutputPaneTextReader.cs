using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.TextManager.Interop;

namespace NetVsMcp.Vsix.Capabilities.Build;

internal static class OutputPaneTextReader
{
    // True when the pane text read after a write contains that write after the text the pane held before it.
    // While the pane still starts with its earlier text the search starts at that text's end, so an earlier copy
    // of the same text (the same line written twice) does not count; a pane cleared meanwhile is searched whole.
    internal static bool ContainsWrite(string before, string after, string written)
    {
        static string Normalize(string value) => value.Replace("\r\n", "\n");
        if (written.Length == 0) return true;
        var previous = Normalize(before);
        var current = Normalize(after);
        var appended = current.StartsWith(previous, StringComparison.Ordinal);
        var start = appended ? previous.Length : 0;
        var expected = Normalize(written).TrimEnd();
        if (expected.Length == 0)
        {
            // A whitespace-only write (such as a bare newline) has no text to find; it is visible once the pane grew.
            return !appended || current.Length > previous.Length;
        }

        return current.IndexOf(expected, start, StringComparison.Ordinal) >= 0;
    }

    public static async Task<string> ReadAsync(AsyncPackage package, OutputWindowPane pane, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        try
        {
            if (pane.TextDocument is TextDocument document)
            {
                var text = document.StartPoint.CreateEditPoint().GetText(document.EndPoint);
                if (!string.IsNullOrEmpty(text)) return text;
            }
        }
        catch (COMException) { }

        // Some VS output panes expose their editor buffer only through the shell,
        // even while the DTE text document returns empty. Reading it does not activate
        // the pane or move the developer's focus.
        try
        {
            if (!Guid.TryParse(pane.Guid, out var id)) return string.Empty;
            var output = await package.GetServiceAsync(typeof(SVsOutputWindow)) as IVsOutputWindow;
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            if (output is null || output.GetPane(ref id, out var native) < 0 || native is null) return string.Empty;
            IVsTextLines? buffer = null;
            if (native is IVsTextBufferProvider provider) provider.GetTextBuffer(out buffer);
            if (buffer is null && native is IVsTextView view) view.GetBuffer(out buffer);
            if (buffer is not null && buffer.GetLastLineIndex(out var line, out var column) >= 0 &&
                buffer.GetLineText(0, 0, line, column, out var text) >= 0) return text ?? string.Empty;
        }
        catch (COMException) { }
        return string.Empty;
    }
}
