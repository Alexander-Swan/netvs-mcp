namespace NetVsMcp.E2E.Infrastructure.Tests.Checks;

/// <summary>The cases about paging read the documented reply of debug_expand and that of 2.5.2 alike.</summary>
public sealed class ExpandedValueTests
{
    private const string Tree = """
        { "expansion": { "root": { "name": "items", "memberPath": [], "nextOffset": 1,
          "children": [ { "name": "[0]", "value": "11", "memberPath": [1] } ] } } }
        """;

    private const string Documented = """
        { "$value": { "[0]": "11" }, "$expansion": { "continuations": [
          { "memberPath": [1], "truncationReason": "maxDepth" }, { "memberPath": [], "nextOffset": 1 } ] } }
        """;

    [Theory]
    [InlineData(Tree)]
    [InlineData(Documented)]
    public void BothFormsReadAlike(string reply)
    {
        var expanded = Read(reply);

        Assert.Equal([("[0]", (object?)"11")], expanded.Members);
        Assert.Equal(1L, expanded.NextOffset);
        Assert.Null(expanded.TruncationReason);
        Assert.Equal([1L], expanded.PathOf("[0]").Items());
    }

    [Fact]
    public void CompleteMembersAreTheReplyItself()
    {
        var expanded = Read("""{ "Value": "5", "Label": "\"inner\"" }""");

        Assert.Equal(["Value", "Label"], expanded.Members.Select(member => member.Name));
        Assert.Null(expanded.NextOffset);
    }

    private static ExpandedValue Read(string reply) =>
        new(JsonValue.TryParse(reply, out var parsed) ? parsed : throw new InvalidDataException(reply));
}
