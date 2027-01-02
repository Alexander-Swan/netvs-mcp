using System;
using System.IO;
using System.Security.Cryptography;
using Microsoft.VisualStudio.ComponentModelHost;
using Microsoft.VisualStudio.Editor;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.TextManager.Interop;

namespace NetVsMcp.Vsix.Capabilities.Editing;

/// <summary>The open document has the change, but its file does not.</summary>
internal sealed class DocumentNotSavedException(string message, Exception? inner = null) : InvalidOperationException(message, inner);

/// <summary>
/// The file under an open document. Visual Studio reloads a file that another program changed only after a moment, or
/// not at all, and saving before that overwrites the change without a question.
/// </summary>
internal static class DocumentFile
{
    internal static string? Hash(string path)
    {
        if (!File.Exists(path)) return null;
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var hash = SHA256.Create();
        return Convert.ToBase64String(hash.ComputeHash(file));
    }

    internal static bool IsReadOnly(string path) => File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReadOnly) != 0;

    /// <summary>Loads the file again. Only for a document without unsaved changes, which this would discard.</summary>
    internal static void Reload(string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (new RunningDocumentTable(ServiceProvider.GlobalProvider).FindDocument(path) is IVsPersistDocData data)
            Microsoft.VisualStudio.ErrorHandler.ThrowOnFailure(data.ReloadDocData(0));
    }

    /// <summary>Whether a document without unsaved changes shows its file. Null when the editor does not tell its encoding.</summary>
    internal static bool? Matches(string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (!File.Exists(path)) return null;
        var data = new RunningDocumentTable(ServiceProvider.GlobalProvider).FindDocument(path);
        if (data is IVsTextBufferProvider provider && provider.GetTextBuffer(out var lines) == Microsoft.VisualStudio.VSConstants.S_OK)
            data = lines;
        var adapters = (Package.GetGlobalService(typeof(SComponentModel)) as IComponentModel)?.GetService<IVsEditorAdaptersFactoryService>();
        if (data is not IVsTextBuffer native || adapters?.GetDocumentBuffer(native) is not { } buffer ||
            !buffer.Properties.TryGetProperty(typeof(ITextDocument), out ITextDocument document))
            return null;
        using var file = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(file, document.Encoding, detectEncodingFromByteOrderMarks: true);
        return string.Equals(reader.ReadToEnd(), buffer.CurrentSnapshot.GetText(), StringComparison.Ordinal);
    }
}
