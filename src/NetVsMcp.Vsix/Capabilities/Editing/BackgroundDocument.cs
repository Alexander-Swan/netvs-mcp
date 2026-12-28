using System;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;

namespace NetVsMcp.Vsix.Capabilities.Editing;

/// <summary>
/// Opens a document in its own tab and leaves the active one active. <c>ItemOperations.OpenFile</c> cannot do that: it
/// activates the document even inside a <see cref="NewDocumentStateScope" /> that asks it not to.
/// </summary>
internal static class BackgroundDocument
{
    internal static void Open(IVsUIShellOpenDocument shell, string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var view = VSConstants.LOGVIEWID_Primary;
        using (new NewDocumentStateScope(__VSNEWDOCUMENTSTATE.NDS_NoActivate, VSConstants.NewDocumentStateReason.Navigation))
        {
            ErrorHandler.ThrowOnFailure(shell.OpenDocumentViaProject(path, ref view, out _, out _, out _, out var frame));
            if (frame is null)
            {
                throw new InvalidOperationException($"Visual Studio did not return a window while opening '{path}'.");
            }

            ErrorHandler.ThrowOnFailure(frame.ShowNoActivate());
        }
    }
}
