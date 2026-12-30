using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.Text;

namespace NetVsMcp.Vsix.Capabilities.Editing;

/// <summary>
/// The new texts of some documents, apart from the solution they were computed in. A workspace refuses a solution that
/// is based on an earlier version of its own, even when every text is the same. That happens after a change to a closed
/// file: Visual Studio writes it to disk and then reads it again.
/// </summary>
internal sealed class SourceTextChange
{
    private readonly Dictionary<DocumentId, SourceText> texts = new();

    private SourceTextChange()
    {
    }

    public static async Task<SourceTextChange> CreateAsync(Solution changed, IEnumerable<DocumentId> documents,
        CancellationToken cancellationToken)
    {
        var change = new SourceTextChange();
        foreach (var id in documents)
        {
            change.texts[id] = await changed.GetDocument(id)!.GetTextAsync(cancellationToken).ConfigureAwait(false);
        }

        return change;
    }

    /// <summary>The same change based on <paramref name="current"/>. The caller has checked that its texts are the expected ones.</summary>
    public Solution ApplyTo(Solution current)
    {
        foreach (var pair in texts)
        {
            current = current.WithDocumentText(pair.Key, pair.Value, PreservationMode.PreserveIdentity);
        }

        return current;
    }
}
