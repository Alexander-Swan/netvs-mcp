namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>Visual Studio's state and the fixture's sources are the same before and after a rejected call.</summary>
internal sealed class NothingChangedCheck(TestCase test) : IndependentCheck(test)
{
    private static readonly string[] States =
        [
            "debug_get_mode",
            "breakpoint_list",
            "edit_list_pending",
            "document_list",
            "task_list_get",
            "startup_project_get",
            "build_configuration_get"
        ];

    private Dictionary<string, object?> _before = [];

    public override async Task Start()
    {
        _before = await ReadAsync();

        if (!JsonValue.Text(_before["debug_get_mode"]).Contains("dbgDesignMode"))
        {
            throw new BlockedException("Visual Studio is not in design mode.");
        }
    }

    public override async Task AfterStep(int number, StepSpec step, ToolReply? reply)
    {
        var after = await ReadAsync();

        var changed = _before
            .Where(pair => !Same(pair.Value, after[pair.Key]))
            .Select(pair => pair.Key)
            .ToArray();

        Require(changed.Length == 0, "the rejected call changed " + string.Join(", ", changed));
        Proven(new { unchanged = _before.Keys });
    }

    private async Task<Dictionary<string, object?>> ReadAsync()
    {
        var state = new Dictionary<string, object?>();

        foreach (var tool in States)
        {
            state[tool] = await Read(tool);
        }

        foreach (var (file, hash) in Test.Run.Files.Hashes())
        {
            state[file] = hash;
        }

        return state;
    }
}
