using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace NetVsMcp.Vsix.Capabilities.Editing;

internal sealed class EditorCapabilityService : IEditorCapabilityService
{
    private readonly PendingEditStore pendingEdits = new();
    private readonly AsyncPackage package;
    private int nextPendingEditId;

    public EditorCapabilityService(AsyncPackage package)
    {
        this.package = package;
    }

    public async Task<EditorDocumentInfo?> GetActiveDocumentAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var document = dte?.ActiveDocument;
        return document is null ? null : EditorDocumentInfo.FromDocument(document);
    }

    public async Task<DocumentListResult> ListDocumentsAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
        var documents = new List<EditorDocumentInfo>();
        foreach (Document document in dte.Documents)
        {
            documents.Add(EditorDocumentInfo.FromDocument(document));
        }

        return new DocumentListResult(
            documents,
            dte.ActiveDocument?.FullName ?? dte.ActiveDocument?.Name ?? string.Empty);
    }

    public async Task<DocumentCloseResult> CloseDocumentAsync(DocumentCloseRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
        var document = GetDocumentForOptionalPath(dte, request.Path, openIfNeeded: false);
        var info = EditorDocumentInfo.FromDocument(document);
        if (!document.Saved && request.Policy == DocumentClosePolicy.NoSave)
        {
            return new DocumentCloseResult(
                false,
                "Document has unsaved changes; choose save or explicit discard before closing.",
                info,
                request.Policy);
        }

        if (!document.Saved &&
            request.Policy == DocumentClosePolicy.Discard &&
            !request.AllowDirtyDiscard)
        {
            return new DocumentCloseResult(
                false,
                "Document has unsaved changes; set allowDirtyDiscard to true to discard them.",
                info,
                request.Policy);
        }

        var saveChanges = request.Policy switch
        {
            DocumentClosePolicy.Save => vsSaveChanges.vsSaveChangesYes,
            DocumentClosePolicy.Discard => vsSaveChanges.vsSaveChangesNo,
            _ => vsSaveChanges.vsSaveChangesNo
        };

        if (!document.Saved && request.Policy == DocumentClosePolicy.Save)
        {
            // Close does not tell whether the save was cancelled.
            try
            {
                Save(document);
            }
            catch (DocumentNotSavedException ex)
            {
                return new DocumentCloseResult(false, "The document was not closed. " + ex.Message, info, request.Policy);
            }
        }

        document.Close(saveChanges);
        return new DocumentCloseResult(true, "Document closed.", CreateClosedDocumentInfo(info), request.Policy);
    }

    public async Task<DocumentReadResult> ReadDocumentAsync(string path, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var resolvedPath = ResolveDocumentPath(dte, path);
        var openDocument = FindOpenDocument(dte, resolvedPath);
        if (openDocument is not null && TryReadTextDocument(openDocument, out var liveText))
        {
            return new DocumentReadResult(
                EditorDocumentInfo.FromDocument(openDocument),
                liveText,
                "live",
                true);
        }

        if (!File.Exists(resolvedPath))
        {
            throw new FileNotFoundException("Document was not open in Visual Studio and was not found on disk.", resolvedPath);
        }

        var diskText = await Task.Run(() => File.ReadAllText(resolvedPath), cancellationToken);
        return new DocumentReadResult(
            new EditorDocumentInfo(
                Path.GetFileName(resolvedPath),
                resolvedPath,
                null,
                false,
                false),
            diskText,
            "disk",
            false);
    }

    public async Task<TextSearchResult> FindInDocumentAsync(EditorFindRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            throw new ArgumentException("Query is required.", nameof(request));
        }

        var maxResults = NormalizeMaxResults(request.MaxResults);
        var read = await ReadDocumentAsync(request.Path, cancellationToken);
        var matches = FindMatches(
            read.Document.Path ?? read.Document.Name ?? request.Path,
            read.Text,
            request.Query,
            request.MatchCase,
            request.WholeWord,
            request.UseRegex,
            maxResults,
            request.ContextLines,
            cancellationToken,
            out var truncated);

        return new TextSearchResult(request.Query, matches.Count, truncated, matches);
    }

    public async Task<TextSearchResult> FindInFilesAsync(FindInFilesRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
        {
            throw new ArgumentException("Query is required.", nameof(request));
        }

        var maxResults = NormalizeMaxResults(request.MaxResults);
        _ = CreateSearchRegex(request.Query, request.MatchCase, request.WholeWord, request.UseRegex); // an invalid pattern fails before any file is read
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");

        // The solution's files (or every file under rootPath), searched directly: Visual Studio's Find Results window
        // is asynchronous UI whose regex search through DTE returned nothing, and it carried no context lines.
        IReadOnlyList<string> files;
        if (string.IsNullOrWhiteSpace(request.RootPath))
        {
            files = SolutionFiles(dte);
        }
        else
        {
            var root = ResolveSearchRoot(dte, request.RootPath);
            if (!Directory.Exists(root))
            {
                throw new DirectoryNotFoundException($"Search root '{root}' does not exist.");
            }

            files = await Task.Run(() => FilesUnder(root, cancellationToken), cancellationToken);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        }

        files = FilterByPattern(files, request.FilePattern);
        var liveText = OpenDocumentTexts(dte); // unsaved edits are searched as the editor shows them
        return await Task.Run(() => SearchFiles(files, path => liveText.TryGetValue(path, out var text) ? text : ReadSearchableFile(path),
            request.Query, request.MatchCase, request.WholeWord, request.UseRegex, maxResults, request.ContextLines, cancellationToken), cancellationToken);
    }

    /// <summary>The files in a folder and its subfolders. A subfolder that cannot be read is left out, like a file that cannot.</summary>
    internal static IReadOnlyList<string> FilesUnder(string root, CancellationToken cancellationToken)
    {
        var files = new List<string>(Directory.GetFiles(root));
        var folders = new Stack<string>(Directory.GetDirectories(root));
        while (folders.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var folder = folders.Pop();
            try
            {
                files.AddRange(Directory.GetFiles(folder));
                foreach (var subfolder in Directory.GetDirectories(folder))
                {
                    folders.Push(subfolder);
                }
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
            {
            }
        }

        return files;
    }

    /// <summary>Searches the files in path order; <paramref name="readText"/> returns null for a file to skip.</summary>
    internal static TextSearchResult SearchFiles(
        IEnumerable<string> files,
        Func<string, string?> readText,
        string query,
        bool matchCase,
        bool wholeWord,
        bool useRegex,
        int maxResults,
        int contextLines,
        CancellationToken cancellationToken)
    {
        var matches = new List<TextSearchMatch>();
        foreach (var file in files.OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = readText(file);
            if (text is null)
            {
                continue;
            }

            var found = FindMatches(file, text, query, matchCase, wholeWord, useRegex, maxResults - matches.Count, contextLines,
                cancellationToken, out var truncated);
            matches.AddRange(found);
            if (matches.Count >= maxResults)
            {
                // truncated only when a match was left out, in this file or a later one
                var more = truncated || HasMoreMatches(files, file, readText, query, matchCase, wholeWord, useRegex, cancellationToken);
                return new TextSearchResult(query, matches.Count, more, matches);
            }
        }

        return new TextSearchResult(query, matches.Count, false, matches);
    }

    private static bool HasMoreMatches(IEnumerable<string> files, string current, Func<string, string?> readText, string query,
        bool matchCase, bool wholeWord, bool useRegex, CancellationToken cancellationToken)
    {
        foreach (var file in files.Where(path => StringComparer.OrdinalIgnoreCase.Compare(path, current) > 0))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var text = readText(file);
            if (text is null)
            {
                continue;
            }

            // The same search as for the results, line by line. With no room left, the first match is one left out.
            FindMatches(file, text, query, matchCase, wholeWord, useRegex, 0, 0, cancellationToken, out var found);
            if (found)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>File-name patterns separated by ';' or ',' ("*.cs;*.xaml"); none means every file.</summary>
    internal static IReadOnlyList<string> FilterByPattern(IEnumerable<string> files, string? filePattern)
    {
        var patterns = (filePattern ?? string.Empty).Split([';', ','], StringSplitOptions.RemoveEmptyEntries)
            .Select(pattern => pattern.Trim()).Where(pattern => pattern.Length > 0 && pattern != "*.*" && pattern != "*")
            .Select(pattern => new Regex("^" + Regex.Escape(pattern).Replace(@"\*", ".*").Replace(@"\?", ".") + "$",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
            .ToList();
        return files.Where(file => patterns.Count == 0 || patterns.Any(pattern => pattern.IsMatch(Path.GetFileName(file))))
            .Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    /// <summary>Text of a file on disk, or null for a binary, oversized or unreadable file.</summary>
    internal static string? ReadSearchableFile(string path)
    {
        try
        {
            var info = new FileInfo(path);
            if (!info.Exists || info.Length > MaxSearchableFileBytes)
            {
                return null;
            }

            var text = File.ReadAllText(path);
            return text.IndexOf('\0') >= 0 ? null : text;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private const long MaxSearchableFileBytes = 16 * 1024 * 1024;

    private static IReadOnlyList<string> SolutionFiles(DTE dte)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var files = new List<string>();
        if (dte.Solution?.Projects is null)
        {
            return files;
        }

        foreach (Project project in dte.Solution.Projects)
        {
            CollectProjectFiles(project, files);
        }

        return files.Where(File.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }

    private static void CollectProjectFiles(Project? project, List<string> files)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            if (project?.ProjectItems is not null)
            {
                CollectItems(project.ProjectItems, files);
            }
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or NotImplementedException or InvalidOperationException)
        {
            // an unloaded or unsupported project contributes no files
        }
    }

    private static void CollectItems(ProjectItems items, List<string> files)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        foreach (ProjectItem item in items)
        {
            try
            {
                if (item.SubProject is not null)
                {
                    CollectProjectFiles(item.SubProject, files); // a project inside a solution folder
                    continue;
                }

                if (string.Equals(item.Kind, EnvDTE.Constants.vsProjectItemKindPhysicalFile, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(item.Kind, EnvDTE.Constants.vsProjectItemKindSolutionItems, StringComparison.OrdinalIgnoreCase))
                {
                    for (short index = 1; index <= item.FileCount; index++)
                    {
                        var name = item.FileNames[index];
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            files.Add(name);
                        }
                    }
                }

                if (item.ProjectItems is not null && item.ProjectItems.Count > 0)
                {
                    CollectItems(item.ProjectItems, files);
                }
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or NotImplementedException or ArgumentException)
            {
            }
        }
    }

    private static Dictionary<string, string> OpenDocumentTexts(DTE dte)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var texts = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (Document document in dte.Documents)
        {
            try
            {
                if (!string.IsNullOrEmpty(document.FullName) && TryReadTextDocument(document, out var text))
                {
                    texts[document.FullName] = text;
                }
            }
            catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ArgumentException)
            {
            }
        }

        return texts;
    }

    public async Task<EditorDocumentInfo> OpenDocumentAsync(string path, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
        var resolvedPath = ResolveDocumentPathForOpen(dte, path);
        if (!File.Exists(resolvedPath))
        {
            throw new FileNotFoundException("Document was not found on disk.", resolvedPath);
        }

        var existingDocument = FindOpenDocument(dte, resolvedPath);
        if (existingDocument is not null)
        {
            existingDocument.Activate();
            return EditorDocumentInfo.FromDocument(existingDocument);
        }

        var openedWindow = dte.ItemOperations.OpenFile(resolvedPath);
        if (openedWindow is null)
        {
            throw new InvalidOperationException($"Visual Studio did not return a window while opening '{resolvedPath}'.");
        }

        openedWindow.Activate();
        var openedDocument = openedWindow.Document;
        if (openedDocument is null)
        {
            throw new InvalidOperationException($"Visual Studio did not return a document while opening '{resolvedPath}'.");
        }

        return EditorDocumentInfo.FromDocument(openedDocument);
    }

    public async Task<SelectionInfo?> GetSelectionAsync(CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        var dte = await GetDteAsync();
        var document = dte?.ActiveDocument;
        if (document?.Selection is not TextSelection selection)
        {
            return null;
        }

        return new SelectionInfo(
            EditorDocumentInfo.FromDocument(document),
            selection.Text,
            selection.AnchorPoint.Line,
            selection.AnchorPoint.LineCharOffset,
            selection.ActivePoint.Line,
            selection.ActivePoint.LineCharOffset,
            selection.IsEmpty);
    }

    public async Task<DocumentMutationResult> WriteDocumentAsync(DocumentWriteRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        try
        {
            var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
            var document = OpenTextDocument(dte, request.Path, request.CreateIfMissing, out var textDocument);

            var editPoint = textDocument.StartPoint.CreateEditPoint();
            ChangeText(document, editPoint, textDocument.EndPoint, request.Text);

            var saved = SaveIfRequested(document, request.SaveAfterWrite);
            return new DocumentMutationResult(
                true,
                null,
                EditorDocumentInfo.FromDocument(document),
                saved,
                request.Text?.Length ?? 0);
        }
        catch (Exception ex)
        {
            return new DocumentMutationResult(false, ex.Message, null, false, 0);
        }
    }

    public async Task<DocumentMutationResult> SaveDocumentAsync(DocumentSaveRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        try
        {
            var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
            var document = GetDocumentForOptionalPath(dte, request.Path, openIfNeeded: false);
            Save(document);

            return new DocumentMutationResult(
                true,
                null,
                EditorDocumentInfo.FromDocument(document),
                true,
                0);
        }
        catch (Exception ex)
        {
            return new DocumentMutationResult(false, ex.Message, null, false, 0);
        }
    }

    public async Task<DocumentMutationResult> InsertAsync(EditorInsertRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        try
        {
            ValidatePosition(request.Line, request.Column);

            var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
            var document = OpenTextDocument(dte, request.Path, createIfMissing: false, out var textDocument);
            RefuseIfFileChanged(document, textDocument);
            var editPoint = textDocument.StartPoint.CreateEditPoint();
            editPoint.MoveToLineAndOffset(request.Line, request.Column);
            ChangeText(document, editPoint, null, request.Text);

            var saved = SaveIfRequested(document, request.SaveAfterEdit);
            return new DocumentMutationResult(
                true,
                null,
                EditorDocumentInfo.FromDocument(document),
                saved,
                request.Text?.Length ?? 0);
        }
        catch (Exception ex)
        {
            return new DocumentMutationResult(false, ex.Message, null, false, 0);
        }
    }

    public async Task<DocumentMutationResult> ReplaceAsync(EditorReplaceRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        try
        {
            ValidateRange(request.StartLine, request.StartColumn, request.EndLine, request.EndColumn);

            var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
            var document = OpenTextDocument(dte, request.Path, createIfMissing: false, out var textDocument);
            RefuseIfFileChanged(document, textDocument);
            var startPoint = textDocument.StartPoint.CreateEditPoint();
            var endPoint = textDocument.StartPoint.CreateEditPoint();
            startPoint.MoveToLineAndOffset(request.StartLine, request.StartColumn);
            endPoint.MoveToLineAndOffset(request.EndLine, request.EndColumn);
            ChangeText(document, startPoint, endPoint, request.Text);

            var saved = SaveIfRequested(document, request.SaveAfterEdit);
            return new DocumentMutationResult(
                true,
                null,
                EditorDocumentInfo.FromDocument(document),
                saved,
                request.Text?.Length ?? 0);
        }
        catch (Exception ex)
        {
            return new DocumentMutationResult(false, ex.Message, null, false, 0);
        }
    }

    public async Task<EditorDocumentInfo> GoToLineAsync(EditorGotoLineRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        ValidatePosition(request.Line, request.Column);

        var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
        var document = OpenTextDocument(dte, request.Path, createIfMissing: false, out _);
        document.Activate();

        if (document.Selection is not TextSelection selection)
        {
            throw new NotSupportedException("The document does not expose a text selection.");
        }

        selection.MoveToLineAndOffset(request.Line, request.Column);
        return EditorDocumentInfo.FromDocument(document);
    }

    public async Task<SelectionInfo> SetSelectionAsync(SelectionSetRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        ValidateRange(request.StartLine, request.StartColumn, request.EndLine, request.EndColumn);

        var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
        var document = OpenTextDocument(dte, request.Path, createIfMissing: false, out _);
        document.Activate();

        if (document.Selection is not TextSelection selection)
        {
            throw new NotSupportedException("The document does not expose a text selection.");
        }

        selection.MoveToLineAndOffset(request.StartLine, request.StartColumn);
        selection.MoveToLineAndOffset(request.EndLine, request.EndColumn, true);

        return new SelectionInfo(
            EditorDocumentInfo.FromDocument(document),
            selection.Text,
            selection.AnchorPoint.Line,
            selection.AnchorPoint.LineCharOffset,
            selection.ActivePoint.Line,
            selection.ActivePoint.LineCharOffset,
            selection.IsEmpty);
    }



    internal const string OrganizeImportsCommand = "Edit.RemoveAndSort";

    private static string ReadDocumentText(Document document)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return document.Object("TextDocument") is TextDocument text
            ? text.StartPoint.CreateEditPoint().GetText(text.EndPoint)
            : string.Empty;
    }

    /// <summary>True once the document text differs from <paramref name="before"/> and has stopped changing.</summary>
    private static async Task<bool> WaitForTextChangeAsync(Document document, string before, CancellationToken cancellationToken)
    {
        var clock = System.Diagnostics.Stopwatch.StartNew();
        string? last = null;
        while (clock.Elapsed < TimeSpan.FromSeconds(3))
        {
            await Task.Delay(100, cancellationToken).ConfigureAwait(true);
            await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            var current = ReadDocumentText(document);
            if (current != before && current == last)
                return true;
            last = current;
        }

        return last is not null && last != before;
    }

    public async Task<DocumentCleanupResult> CleanupDocumentAsync(DocumentCleanupRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        try
        {
            if (request.OrganizeImports)
            {
                // While the projects load, the command is refused for the document, or runs and changes nothing.
                await Navigation.SolutionLoadWaiter.WaitAsync(package, cancellationToken);
                await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
            }

            var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
            var document = OpenTextDocument(dte, request.Path, createIfMissing: false, out _);
            document.Activate();

            const string command = "Edit.FormatDocument";
            dte.ExecuteCommand(command);

            bool? organized = null;
            string? importsMessage = null;
            if (request.OrganizeImports)
            {
                // Remove and Sort Usings (C#) / Organize Imports (VB); other languages have no such command.
                try
                {
                    var before = ReadDocumentText(document);
                    dte.ExecuteCommand(OrganizeImportsCommand);
                    organized = true;
                    // The command computes its edit in the background and applies it after returning: wait for the
                    // buffer to change and settle so the result (and a save) reflects the organized imports.
                    if (!await WaitForTextChangeAsync(document, before, cancellationToken))
                        importsMessage = "No import changes were applied: the imports were already organized, or Visual Studio did not finish within 3 seconds.";
                }
                catch (System.Runtime.InteropServices.COMException ex)
                {
                    organized = false;
                    importsMessage = $"'{OrganizeImportsCommand}' is not available for this document: {ex.Message}";
                }
            }

            var saved = SaveIfRequested(document, request.SaveAfterCleanup);
            return new DocumentCleanupResult(
                true,
                true,
                null,
                EditorDocumentInfo.FromDocument(document),
                saved,
                organized == true ? command + ", " + OrganizeImportsCommand : command,
                organized,
                importsMessage);
        }
        catch (Exception ex)
        {
            return new DocumentCleanupResult(false, false, ex.Message, null, false, "Edit.FormatDocument");
        }
    }

    public async Task<EditPreviewResult> PreviewEditAsync(EditPreviewRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        try
        {
            var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
            var operation = NormalizeEditOperation(request.Operation);
            var resolvedPath = ResolveDocumentPath(dte, request.Path);
            var originalText = CaptureOriginalText(dte, request, operation, resolvedPath, out var snapshot);
            var info = CreatePendingEditInfo(
                NextPendingEditId(),
                operation,
                resolvedPath,
                originalText,
                request);
            // The range shown in the preview is not enough to validate saved coordinates:
            // changes anywhere in the document can shift an insertion or replacement.
            pendingEdits.Add(new PendingEdit(info, ClonePreviewRequest(request, resolvedPath, operation), snapshot));

            return new EditPreviewResult(true, null, info);
        }
        catch (Exception ex)
        {
            return new EditPreviewResult(false, ex.Message, null);
        }
    }

    public async Task<EditDecisionResult> ApproveEditAsync(EditDecisionRequest request, CancellationToken cancellationToken)
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);
        var dte = await GetDteAsync() ?? throw new InvalidOperationException("Visual Studio DTE service is unavailable.");
        cancellationToken.ThrowIfCancellationRequested();

        Document? document = null;
        TextDocument? textDocument = null;
        return pendingEdits.Approve(request.EditId,
            edit =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                // Open before validating so any disk reload has already happened. Keep the
                // same text document through validation and mutation, without an await.
                var snapshot = CaptureEditSnapshot(dte, edit.Request.Path);
                if (!snapshot.Exists)
                    return snapshot;
                document = OpenTextDocument(dte, edit.Request.Path, false, out textDocument);
                return SnapshotOf(document, textDocument, edit.Request.Path);
            },
            edit =>
            {
                ThreadHelper.ThrowIfNotOnUIThread();
                cancellationToken.ThrowIfCancellationRequested();
                var preview = edit.Request;
                if (document is null || textDocument is null)
                {
                    // The preview targeted a missing file. CreateNew also protects against
                    // another process creating even an empty file after the snapshot check.
                    if (!preview.CreateIfMissing)
                        throw new FileNotFoundException("Document was not found on disk.", preview.Path);
                    var directory = Path.GetDirectoryName(preview.Path);
                    if (!string.IsNullOrEmpty(directory))
                        Directory.CreateDirectory(directory);
                    using (File.Open(preview.Path, FileMode.CreateNew, FileAccess.Write, FileShare.Read)) { }
                    document = OpenTextDocument(dte, preview.Path, false, out textDocument);
                    if (!string.IsNullOrEmpty(textDocument.StartPoint.CreateEditPoint().GetText(textDocument.EndPoint)))
                        throw new InvalidOperationException("Document changed since this edit was previewed. Create a fresh preview.");
                }

                var start = textDocument.StartPoint.CreateEditPoint();
                TextPoint? end = null;
                switch (edit.Info.Operation)
                {
                    case "write":
                        end = textDocument.EndPoint;
                        break;
                    case "insert":
                        start.MoveToLineAndOffset(preview.Line, preview.Column);
                        break;
                    case "replace":
                        var endPoint = textDocument.StartPoint.CreateEditPoint();
                        start.MoveToLineAndOffset(preview.StartLine, preview.StartColumn);
                        endPoint.MoveToLineAndOffset(preview.EndLine, preview.EndColumn);
                        end = endPoint;
                        break;
                    default:
                        throw new InvalidOperationException("Unsupported pending edit operation.");
                }
                ChangeText(document, start, end, preview.Text);
                var saved = SaveIfRequested(document, request.SaveAfterApply || preview.SaveAfterEdit);
                return new DocumentMutationResult(true, null, EditorDocumentInfo.FromDocument(document),
                    saved, preview.Text?.Length ?? 0);
            });
    }

    public Task<EditDecisionResult> RejectEditAsync(EditDecisionRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(pendingEdits.Reject(request.EditId));
    }

    public Task<PendingEditListResult> ListPendingEditsAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        return Task.FromResult(new PendingEditListResult(pendingEdits.List()));
    }

    private async Task<DTE?> GetDteAsync()
    {
        await ThreadHelper.JoinableTaskFactory.SwitchToMainThreadAsync();
        return await package.GetServiceAsync(typeof(DTE)) as DTE;
    }

    internal static EditorDocumentInfo CreateClosedDocumentInfo(EditorDocumentInfo document) =>
        new(
            document.Name,
            document.Path,
            document.Language,
            isOpen: false,
            isSaved: true);

    private static Document? FindOpenDocument(DTE? dte, string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (dte?.Documents is null)
        {
            return null;
        }

        foreach (Document document in dte.Documents)
        {
            if (string.Equals(document.FullName, path, StringComparison.OrdinalIgnoreCase))
            {
                return document;
            }
        }

        return null;
    }

    private static bool TryReadTextDocument(Document document, out string text)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        text = string.Empty;

        if (document.Object("TextDocument") is not TextDocument textDocument)
        {
            return false;
        }

        var editPoint = textDocument.StartPoint.CreateEditPoint();
        text = editPoint.GetText(textDocument.EndPoint);
        return true;
    }

    private static IReadOnlyCollection<TextSearchMatch> FindMatches(
        string path,
        string text,
        string query,
        bool matchCase,
        bool wholeWord,
        bool useRegex,
        int maxResults,
        int contextLines,
        CancellationToken cancellationToken,
        out bool truncated)
    {
        truncated = false;
        var matches = new List<TextSearchMatch>();
        var regex = CreateSearchRegex(query, matchCase, wholeWord, useRegex);
        var lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var contextSpan = Math.Max(0, contextLines);
        for (var i = 0; i < lines.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            foreach (Match match in regex.Matches(lines[i]))
            {
                if (matches.Count >= maxResults)
                {
                    truncated = true;
                    return matches;
                }

                var beforeStart = Math.Max(0, i - contextSpan);
                var before = contextSpan == 0 ? Array.Empty<string>() : CopyRange(lines, beforeStart, i);
                var afterEnd = Math.Min(lines.Length, i + 1 + contextSpan);
                var after = contextSpan == 0 ? Array.Empty<string>() : CopyRange(lines, i + 1, afterEnd);

                matches.Add(new TextSearchMatch(
                    path,
                    i + 1,
                    match.Index + 1,
                    lines[i],
                    match.Value,
                    before,
                    after));
            }
        }

        return matches;
    }

    private static string[] CopyRange(string[] source, int start, int endExclusive)
    {
        var length = Math.Max(0, endExclusive - start);
        var result = new string[length];
        Array.Copy(source, start, result, 0, length);
        return result;
    }

    private static Regex CreateSearchRegex(string query, bool matchCase, bool wholeWord, bool useRegex)
    {
        var pattern = useRegex ? query : Regex.Escape(query);
        if (wholeWord)
        {
            pattern = $@"\b(?:{pattern})\b";
        }

        var options = RegexOptions.CultureInvariant;
        if (!matchCase)
        {
            options |= RegexOptions.IgnoreCase;
        }

        return new Regex(pattern, options, TimeSpan.FromSeconds(2));
    }

    private static int NormalizeMaxResults(int maxResults)
    {
        if (maxResults <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxResults), "Max results must be greater than zero.");
        }

        return Math.Min(maxResults, 1000);
    }

    private static string ResolveSearchRoot(DTE? dte, string rootPath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (!string.IsNullOrWhiteSpace(rootPath))
        {
            var trimmedRoot = rootPath.Trim();
            if (Path.IsPathRooted(trimmedRoot))
            {
                return Path.GetFullPath(trimmedRoot);
            }

            var solutionPath = dte?.Solution?.FullName;
            if (!string.IsNullOrWhiteSpace(solutionPath))
            {
                var solutionDirectory = Path.GetDirectoryName(solutionPath);
                if (!string.IsNullOrWhiteSpace(solutionDirectory))
                {
                    return Path.GetFullPath(Path.Combine(solutionDirectory, trimmedRoot));
                }
            }

            return Path.GetFullPath(trimmedRoot);
        }

        var defaultSolutionPath = dte?.Solution?.FullName;
        if (!string.IsNullOrWhiteSpace(defaultSolutionPath))
        {
            return Path.GetDirectoryName(defaultSolutionPath) ?? Environment.CurrentDirectory;
        }

        var activeDocument = dte?.ActiveDocument?.FullName;
        if (!string.IsNullOrWhiteSpace(activeDocument))
        {
            return Path.GetDirectoryName(activeDocument) ?? Environment.CurrentDirectory;
        }

        return Environment.CurrentDirectory;
    }

    private static string CaptureOriginalText(DTE dte, EditPreviewRequest request, string operation, string resolvedPath,
        out EditDocumentSnapshot snapshot)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        // A preview of text that the file no longer has could never be approved.
        if (FindOpenDocument(dte, resolvedPath) is { Saved: true } && DocumentFile.Matches(resolvedPath) == false)
            DocumentFile.Reload(resolvedPath);

        if (operation == "write")
        {
            snapshot = CaptureEditSnapshot(dte, resolvedPath);
            if (snapshot.Exists || request.CreateIfMissing)
                return snapshot.Text;
            throw new FileNotFoundException("Document was not found for edit preview.", resolvedPath);
        }

        if (operation == "insert")
        {
            ValidatePosition(request.Line, request.Column);
            var opened = OpenTextDocument(dte, resolvedPath, createIfMissing: false, out var insertDocument);
            snapshot = SnapshotOf(opened, insertDocument, resolvedPath);
            return string.Empty;
        }

        ValidateRange(request.StartLine, request.StartColumn, request.EndLine, request.EndColumn);
        var document = OpenTextDocument(dte, resolvedPath, createIfMissing: false, out var textDocument);
        snapshot = SnapshotOf(document, textDocument, resolvedPath);
        var startPoint = textDocument.StartPoint.CreateEditPoint();
        var endPoint = textDocument.StartPoint.CreateEditPoint();
        startPoint.MoveToLineAndOffset(request.StartLine, request.StartColumn);
        endPoint.MoveToLineAndOffset(request.EndLine, request.EndColumn);
        return startPoint.GetText(endPoint);
    }

    private static Document OpenTextDocument(DTE dte, string path, bool createIfMissing, out TextDocument textDocument)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var resolvedPath = ResolveDocumentPath(dte, path);
        if (!File.Exists(resolvedPath))
        {
            if (!createIfMissing)
            {
                throw new FileNotFoundException("Document was not found on disk.", resolvedPath);
            }

            var directory = Path.GetDirectoryName(resolvedPath);
            if (!string.IsNullOrWhiteSpace(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(resolvedPath, string.Empty);
        }

        var document = FindOpenDocument(dte, resolvedPath);
        if (document is null)
        {
            // Opening for an edit must not take focus from the document someone is working in.
            var shell = Package.GetGlobalService(typeof(SVsUIShellOpenDocument)) as IVsUIShellOpenDocument
                ?? throw new InvalidOperationException("Visual Studio's document service is unavailable.");
            BackgroundDocument.Open(shell, resolvedPath);
            document = FindOpenDocument(dte, resolvedPath)
                ?? throw new InvalidOperationException($"Visual Studio did not return a document while opening '{resolvedPath}'.");
        }

        // Buffer edits do not require focus. Reactivating an already open document
        // can remain inside VS's OLE activation loop while the debugger is paused.
        // Explicit open/navigation callers activate their document separately.

        textDocument = document.Object("TextDocument") as TextDocument
            ?? throw new NotSupportedException("The document is not a text document.");
        return document;
    }

    private static Document GetDocumentForOptionalPath(DTE dte, string path, bool openIfNeeded)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (string.IsNullOrWhiteSpace(path))
        {
            return dte.ActiveDocument ?? throw new InvalidOperationException("No active document is available.");
        }

        var resolvedPath = ResolveDocumentPath(dte, path);
        var document = FindOpenDocument(dte, resolvedPath);
        if (document is not null)
        {
            return document;
        }

        if (!openIfNeeded)
        {
            throw new FileNotFoundException("Document is not open in Visual Studio.", resolvedPath);
        }

        var openedWindow = dte.ItemOperations.OpenFile(resolvedPath);
        openedWindow.Activate();
        return openedWindow.Document;
    }

    private static bool SaveIfRequested(Document document, bool save)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (!save)
        {
            return false;
        }

        Save(document);
        return true;
    }

    /// <summary>Puts the text at the start, in place of the text up to the end if there is one.</summary>
    private static void ChangeText(Document document, EditPoint start, TextPoint? end, string? text)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        try
        {
            if (end is not null) start.Delete(end);
            start.Insert(text ?? string.Empty);
        }
        catch (System.Runtime.InteropServices.COMException ex) when (DocumentFile.IsReadOnly(document.FullName))
        {
            // Visual Studio asks what to do with a read-only file. A cancelled dialog gives only an error number.
            throw new InvalidOperationException(
                "The file is read-only, and Visual Studio did not change the document. Make the file writable and repeat the edit.", ex);
        }
    }

    private static void Save(Document document)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        Exception? failure = null;
        try
        {
            document.Save();
        }
        catch (System.Runtime.InteropServices.COMException ex)
        {
            failure = ex;
        }

        // Visual Studio reports no error when its dialog about the file is cancelled.
        if (!document.Saved)
            throw new DocumentNotSavedException(
                (DocumentFile.IsReadOnly(document.FullName)
                    ? "The file is read-only, and Visual Studio did not save it. Make the file writable and call document_save. "
                    : "Visual Studio did not save the file. Call document_save to try again. ")
                + "The open document still has its unsaved changes: do not repeat an edit."
                + (failure is null ? string.Empty : " " + failure.Message), failure);
        if (failure is not null)
            System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
    }

    private static void ValidatePosition(int line, int column)
    {
        if (line < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(line), "Line must be 1 or greater.");
        }

        if (column < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(column), "Column must be 1 or greater.");
        }
    }

    private static void ValidateRange(int startLine, int startColumn, int endLine, int endColumn)
    {
        ValidatePosition(startLine, startColumn);
        ValidatePosition(endLine, endColumn);

        if (endLine < startLine || (endLine == startLine && endColumn < startColumn))
        {
            throw new ArgumentException("End position must be greater than or equal to start position.");
        }
    }

    private static string NormalizeEditOperation(string operation)
    {
        var normalized = (operation ?? string.Empty).Trim().ToLowerInvariant();
        if (normalized is "write" or "insert" or "replace")
        {
            return normalized;
        }

        throw new ArgumentException("Edit operation must be one of: write, insert, replace.", nameof(operation));
    }

    private string NextPendingEditId()
    {
        var id = Interlocked.Increment(ref nextPendingEditId);
        return $"edit-{id:000000}";
    }

    private static PendingEditInfo CreatePendingEditInfo(
        string editId,
        string operation,
        string resolvedPath,
        string originalText,
        EditPreviewRequest request)
    {
        var proposedText = request.Text ?? string.Empty;
        var summary = operation switch
        {
            "write" => $"Replace full document text in {Path.GetFileName(resolvedPath)} ({originalText.Length} -> {proposedText.Length} chars).",
            "insert" => $"Insert {proposedText.Length} chars at {request.Line}:{request.Column} in {Path.GetFileName(resolvedPath)}.",
            "replace" => $"Replace range {request.StartLine}:{request.StartColumn}-{request.EndLine}:{request.EndColumn} in {Path.GetFileName(resolvedPath)} ({originalText.Length} -> {proposedText.Length} chars).",
            _ => $"Edit {Path.GetFileName(resolvedPath)}."
        };

        return new PendingEditInfo(
            editId,
            operation,
            resolvedPath,
            summary,
            originalText,
            proposedText,
            operation == "write" ? null : operation == "insert" ? request.Line : request.StartLine,
            operation == "write" ? null : operation == "insert" ? request.Column : request.StartColumn,
            operation == "replace" ? request.EndLine : null,
            operation == "replace" ? request.EndColumn : null,
            originalText.Length,
            proposedText.Length,
            DateTimeOffset.UtcNow);
    }

    private static EditPreviewRequest ClonePreviewRequest(EditPreviewRequest request, string resolvedPath, string operation)
    {
        return new EditPreviewRequest
        {
            Operation = operation,
            Path = resolvedPath,
            Text = request.Text ?? string.Empty,
            CreateIfMissing = request.CreateIfMissing,
            SaveAfterEdit = request.SaveAfterEdit,
            Line = request.Line,
            Column = request.Column,
            StartLine = request.StartLine,
            StartColumn = request.StartColumn,
            EndLine = request.EndLine,
            EndColumn = request.EndColumn
        };
    }

    private static string ResolveDocumentPath(DTE? dte, string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        return DocumentPathResolver.Resolve(dte, path, parameterName: nameof(path));
    }

    private static string ResolveDocumentPathForOpen(DTE dte, string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var resolvedPath = ResolveDocumentPath(dte, path);
        if (File.Exists(resolvedPath) || Path.IsPathRooted(path.Trim()))
        {
            return resolvedPath;
        }

        return FindSolutionItemByRelativePath(dte.Solution, path.Trim()) ?? resolvedPath;
    }

    private static string? FindSolutionItemByRelativePath(Solution? solution, string relativePath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        var normalizedRelativePath = NormalizeRelativePath(relativePath);
        if (string.IsNullOrWhiteSpace(normalizedRelativePath))
        {
            return null;
        }

        foreach (Project project in EnumerateProjects(solution))
        {
            var match = FindProjectItemByRelativePath(project.ProjectItems, normalizedRelativePath);
            if (match is not null)
            {
                return match;
            }
        }

        return null;
    }

    private static IEnumerable<Project> EnumerateProjects(Solution? solution)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (solution?.Projects is null)
        {
            yield break;
        }

        foreach (Project project in solution.Projects)
        {
            foreach (var child in EnumerateProject(project))
            {
                yield return child;
            }
        }
    }

    private static IEnumerable<Project> EnumerateProject(Project project)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        yield return project;

        if (project.ProjectItems is null)
        {
            yield break;
        }

        foreach (ProjectItem item in project.ProjectItems)
        {
            if (item.SubProject is not null)
            {
                foreach (var child in EnumerateProject(item.SubProject))
                {
                    yield return child;
                }
            }
        }
    }

    private static string? FindProjectItemByRelativePath(ProjectItems? items, string normalizedRelativePath)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        if (items is null)
        {
            return null;
        }

        foreach (ProjectItem item in items)
        {
            var itemPath = GetProjectItemPath(item);
            if (itemPath is not null && PathEndsWithRelativePath(itemPath, normalizedRelativePath))
            {
                return itemPath;
            }

            var child = FindProjectItemByRelativePath(item.ProjectItems, normalizedRelativePath);
            if (child is not null)
            {
                return child;
            }
        }

        return null;
    }

    private static string? GetProjectItemPath(ProjectItem item)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        try
        {
            return item.FileCount > 0 ? item.FileNames[1] : null;
        }
        catch
        {
            return null;
        }
    }

    private static bool PathEndsWithRelativePath(string path, string normalizedRelativePath)
    {
        var normalizedPath = NormalizeRelativePath(path);
        return normalizedPath.Equals(normalizedRelativePath, StringComparison.OrdinalIgnoreCase)
            || normalizedPath.EndsWith(Path.DirectorySeparatorChar + normalizedRelativePath, StringComparison.OrdinalIgnoreCase);
    }

    private static string NormalizeRelativePath(string path)
    {
        return path.Trim()
            .Replace(Path.AltDirectorySeparatorChar, Path.DirectorySeparatorChar)
            .TrimStart(Path.DirectorySeparatorChar);
    }

    private static EditDocumentSnapshot CaptureEditSnapshot(DTE dte, string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var document = FindOpenDocument(dte, path);
        if (document is not null)
        {
            if (document.Object("TextDocument") is not TextDocument textDocument)
                throw new NotSupportedException("The document is not a text document.");
            return SnapshotOf(document, textDocument, path);
        }
        return File.Exists(path)
            ? new EditDocumentSnapshot(true, File.ReadAllText(path), DocumentFile.Hash(path))
            : new EditDocumentSnapshot(false, string.Empty);
    }

    /// <summary>
    /// Refuses a direct edit when another program changed the file: saving would overwrite that change, and the position
    /// of the edit belongs to the old text. Shows the new text, so that the caller can read it and edit again.
    /// </summary>
    private static void RefuseIfFileChanged(Document document, TextDocument textDocument)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (!document.Saved || DocumentFile.Matches(document.FullName) != false)
            return;

        var before = textDocument.StartPoint.CreateEditPoint().GetText(textDocument.EndPoint);
        DocumentFile.Reload(document.FullName);
        var after = textDocument.StartPoint.CreateEditPoint().GetText(textDocument.EndPoint);
        if (!string.Equals(before, after, StringComparison.Ordinal))
            throw new InvalidOperationException(
                "The file changed on disk since Visual Studio loaded it. No changes were applied. "
                + "The document now shows the new text: read it and repeat the edit with positions in that text.");
    }

    private static EditDocumentSnapshot SnapshotOf(Document document, TextDocument textDocument, string path)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        var saved = document.Saved;
        return new EditDocumentSnapshot(true, textDocument.StartPoint.CreateEditPoint().GetText(textDocument.EndPoint),
            DocumentFile.Hash(path), !saved, saved ? DocumentFile.Matches(path) : null);
    }
}
