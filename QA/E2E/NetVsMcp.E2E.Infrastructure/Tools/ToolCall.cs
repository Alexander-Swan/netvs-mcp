namespace NetVsMcp.E2E.Infrastructure.Tools;

/// <summary>One call of a tool: its name and the arguments that are sent. An argument that is null is left out.</summary>
internal abstract class ToolCall(string tool, params (string Name, object? Value)[] arguments)
{
    public string Tool { get; } = tool;

    public Dictionary<string, object?> Arguments { get; } = arguments
        .Where(argument => argument.Value is not null)
        .ToDictionary(
            argument => argument.Name,
            argument => argument.Value is Number number
                ? number.Value
                : argument.Value);

    /// <summary>Adds arguments that several calls share, such as the stop a call has to match.</summary>
    public ToolCall With(object shared)
    {
        foreach (var (name, value) in Json.Arguments(shared))
        {
            Arguments.Add(name, value);
        }

        return this;
    }
}
