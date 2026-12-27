namespace NetVsMcp.E2E.Infrastructure.Checks;

/// <summary>
/// The members in a reply of <c>debug_expand</c>. The documented reply names them directly; the reply of 2.5.2 holds
/// the tree of the debugger instead. The cases about paging read both, so that S12-C022 alone judges the form.
/// </summary>
internal sealed class ExpandedValue
{
    private readonly object? _value;
    private readonly List<object?> _continuations;

    public ExpandedValue(object? reply)
    {
        Tree = reply.Get("expansion").Get("root");
        _value = reply.Get("$value") ?? reply;
        _continuations = reply.Get("$expansion").Items("continuations");
        // Members without a unique name are documented to come as the tree.
        Tree ??= _value.Get("children") is List<object?> ? _value : null;
    }

    private object? Tree { get; }

    public IEnumerable<(string Name, object? Value)> Members => Tree is not null
        ? Tree.Items("children").Select(child => (child.GetString("name") ?? "", child.Get("value")))
        : (_value as Dictionary<string, object?> ?? []).Select(pair => (pair.Key, pair.Value));

    public long? NextOffset => Root.GetInteger("nextOffset");

    public string? TruncationReason => Root.GetString("truncationReason");

    /// <summary>The path that opens a member again.</summary>
    public object? PathOf(string member) => Tree is not null
        ? Tree.Items("children")
            .FirstOrDefault(child => child.GetString("name") == member)
            .Get("memberPath")
        : _continuations.Select(item => item.Get("memberPath")).FirstOrDefault(path => path.Items().Count > 0);

    /// <summary>Where the evidence about the expanded value itself is, and not about one of its members.</summary>
    private object? Root => Tree ?? _continuations.FirstOrDefault(item => item.Items("memberPath").Count == 0);
}
