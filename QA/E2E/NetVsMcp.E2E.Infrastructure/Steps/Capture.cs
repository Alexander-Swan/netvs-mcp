namespace NetVsMcp.E2E.Infrastructure.Steps;

/// <summary>
/// Reads values out of a reply for later steps. A plain name is looked up anywhere in the reply; <c>name=path</c> uses
/// the
/// path syntax of <see cref="ReplyCheck"/>, optionally followed by <c>=~regex</c> to keep the regex's first group.
/// </summary>
internal static class Capture
{
    public static object? ByPath(string text, string expression)
    {
        var parts = expression.Split("=~", 2);
        var found = ReplyCheck.Select(text, parts[0]);

        if (parts.Length == 2)
        {
            found = [.. found
                .Select(visit => Regex.Match(JsonValue.Text(visit), parts[1]))
                .Where(match => match.Success)
                .Select(match => (object?)match.Groups[1].Value)];
        }

        // Through a wildcard the capture keeps every value.
        return parts[0].Contains('*') ? found : found.FirstOrDefault();
    }

    public static object? ByName(object? reply, string name, string workerThread = "")
    {
        if (reply is string text)
        {
            return text;
        }

        return reply.Find(name) ?? Derived(reply, name, workerThread)
            // newStopId is the stopId of this reply.
            ?? (name.StartsWith("new", StringComparison.Ordinal) && name.Length > 3
                ? reply.Find(char.ToLowerInvariant(name[3]) + name[4..])
                : null);
    }

    /// <summary>The value next to a property with a given value, searched breadth first.</summary>
    public static object? BySelection(object? reply, Selection selection)
    {
        var queue = new Queue<object?>([reply]);

        while (queue.TryDequeue(out var value))
        {
            if (value.Get(selection.Property) is string found
                && found == selection.Value
                && value.Get(selection.Capture) is { } captured)
            {
                return captured;
            }

            foreach (var child in value is Dictionary<string, object?> map ? map.Values : value.Items().AsEnumerable())
            {
                queue.Enqueue(child);
            }
        }

        return null;
    }

    private static object? Derived(object? reply, string name, string workerThread)
    {
        object? First(string list, Func<object?, bool> condition) =>
            reply.Find(list).Items().FirstOrDefault(condition);

        bool IsNamedMain(string? threadName) =>
            threadName?.Contains("main", StringComparison.OrdinalIgnoreCase) == true;

        switch (name)
        {
            case "callerFrame":
                return reply.Find("frames").Items().ElementAtOrDefault(1).Get("index");
            case "workerThreadId":
                return First("threads", thread => thread.GetString("name") == workerThread).Get("id");
            case "mainThreadId":
                var mainThread = First("threads", thread => thread.IsTrue("isCurrent"))
                    ?? First("threads", thread => IsNamedMain(thread.GetString("name")));

                return mainThread.Get("id");
            case "w1":
                return reply.Find("expression") is Dictionary<string, object?> { Count: 1 } values
                    && long.TryParse(
                        JsonValue.Text(values.Values.Single()),
                        CultureInfo.InvariantCulture,
                        out var number) ? number : null;
            case "fallbackUrl":
                return reply.Find("url");
            case "itemsNext":
                return reply.Find("nextOffset");
            case "innerPath":
                return new ExpandedValue(reply.Unwrap()).PathOf("Inner");
            case "sharedName" or "prereq" or "tpName":
                return reply.Find("name");
            case "dialogId":
                return Dialog().Get("dialogId");
            case "cancelButtonId":
                return Dialog()
                    .Items("buttons")
                    .FirstOrDefault(button => button.GetString("name") == "Cancel")
                    .Get("buttonId");
            case "wasThrown":
                return reply.Find("breakWhenThrown");
            case "index":
                return First("items", item => item.GetString("description") == "QA task").Get("index");
            case "startup":
                return (reply.Find("projects").Items().FirstOrDefault() as string)?.Split('\\')[0];
            case "firstId":
                return reply.Find("elements").Items().FirstOrDefault().Get("id");
            default:
                return null;
        }

        object? Dialog()
        {
            var dialogs = reply.Find("dialogs");

            return (dialogs is string json ? JsonValue.ParseOrText(json) : dialogs).Items().FirstOrDefault();
        }
    }
}
