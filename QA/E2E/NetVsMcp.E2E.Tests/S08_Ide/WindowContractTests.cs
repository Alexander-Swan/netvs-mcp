using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S08_Ide;

/// <summary>Tool windows that were never open. In the contract solution.</summary>
public sealed class WindowContractTests(RunFixture fixture) : QaSuite(fixture)
{
    [QaCase("S08-C001", "Windows: hiding one that was never open does not create it", Priority.P2,
        Fixture.Contracts, Tools = "toolwindow_hide window_list")]
    public Task HidingAWindowThatWasNeverOpenDoesNotCreateIt() => Contract(async test =>
    {
        string[] candidates = ["Bookmarks", "Object Browser", "Class View", "Document Outline", "Command Window"];

        RequireEnglish(test);
        var before = await CaptionsAsync(test);
        var caption = candidates.FirstOrDefault(name => !before.Contains(name));

        if (caption is null)
        {
            throw new BlockedException("Every candidate window was open before in this Visual Studio.");
        }

        await test.Try(new ToolwindowHide(caption));
        var added = (await CaptionsAsync(test)).Except(before).ToArray();

        test.Check(added.Length == 0, $"Hiding {caption} created a window: {string.Join(", ", added)}");
    });

    private static async Task<HashSet<string>> CaptionsAsync(ContractSteps test) =>
        (await test.Ok(new WindowList()))
            .Items()
            .Select(window => window.GetString("caption") ?? "")
            .ToHashSet();
}
