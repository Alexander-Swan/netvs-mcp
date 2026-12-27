namespace NetVsMcp.E2E.Infrastructure.Mcp;

/// <summary>Which button to press on an unexpected dialog. Prefers the one that dismisses it without consent.</summary>
internal static class DialogPolicy
{
    private static readonly string[] Dismissing = ["close", "cancel", "ok", "no", "disable"];

    public static object? Choose(object? dialog, bool cleanup)
    {
        var buttons = new Dictionary<string, object?>();

        foreach (var button in dialog.Items("buttons").AsEnumerable().Reverse())
        {
            // In a duplicated name, the first enabled button wins.
            if (button.GetString("name") is { Length: > 0 } name && button.Get("isEnabled") is not false)
            {
                buttons[Normalize(name)] = button;
            }
        }

        var message = dialog.GetString("message") ?? "";
        IEnumerable<string> order;

        if (cleanup
            && (dialog.GetString("title") + " " + message).Contains("save changes", StringComparison.OrdinalIgnoreCase)
            && buttons.ContainsKey("don't save"))
        {
            // The fixture is disposable, and Close would only cancel closing Visual Studio.
            order = ["don't save"];
        }
        else if (message.Contains("stop debugging", StringComparison.OrdinalIgnoreCase)
            && (buttons.ContainsKey("yes") || buttons.ContainsKey("no")))
        {
            order = cleanup ? ["yes"] : ["no", "cancel"];
        }
        else
        {
            order = cleanup ? [.. Dismissing, "yes"] : Dismissing;
        }

        return order.Select(name => buttons.GetValueOrDefault(name)).FirstOrDefault(button => button is not null);
    }

    /// <summary>
    /// The Yes button of the question whether to stop debugging, in any display language: the message repeats the
    /// captions
    /// of its first two buttons, Yes and No, on its second and third line. Only for an instance that was told to close.
    /// </summary>
    public static object? StopDebugging(object? dialog)
    {
        var buttons = dialog.Items("buttons");

        if (buttons.Count < 2)
        {
            return null;
        }

        var message = dialog.GetString("message") ?? "";
        var captions = buttons.Take(2).Select(button => button.GetString("name"));

        return message.Split("\r\n").Skip(1).Take(2).SequenceEqual(captions)
            || message.Contains("debugging", StringComparison.Ordinal)
            ? buttons[0]
            : null;
    }

    private static string Normalize(string name) => name.Replace("&", "").Trim().ToLowerInvariant();
}
