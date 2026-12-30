namespace NetVsMcp.E2E.Tests.S01_Discovery;

/// <summary>What the tool list says about the effects of a tool.</summary>
public sealed class AnnotationTests(RunFixture fixture) : QaSuite(fixture)
{
    private static readonly string[] Changing =
    [
        "build_cancel", "code_go_to_definition", "debug_eval_many", "debug_evaluate", "debug_hot_reload_apply",
        "debug_wait_for_break", "document_close", "open_relevant_files", "symbol_context", "test_discover",
    ];

    [QaCase("S01-C001", "Tool list: tools that change state are not marked as read-only", Priority.P1, Fixture.None)]
    public Task ChangingToolsAreNotReadOnly() => Contract(test =>
    {
        var wrong = Changing.Where(test.Client.Inventory.IsReadOnly).ToArray();
        test.Check(wrong.Length == 0, $"Marked as read-only: {string.Join(", ", wrong)}.");

        test.Check(
            test.Client.Inventory.IsReadOnly("document_read"),
            "A tool that only reads is still marked as read-only.");

        return Task.CompletedTask;
    });
}
