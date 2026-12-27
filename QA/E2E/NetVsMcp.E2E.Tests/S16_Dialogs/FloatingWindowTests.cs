using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S16_Dialogs;

/// <summary>Windows that a dialog disables, but that are no dialogs. In the contract solution.</summary>
public sealed class FloatingWindowTests(RunFixture fixture) : QaSuite(fixture)
{
    private const string FloatingWindow = "Output";

    [QaCase("S16-C002", "Dialogs: a floating tool window is not listed as one", Priority.P1, Fixture.Contracts,
        Tools = "dialog_list dialog_respond execute_command toolwindow_show window_activate")]
    public Task AFloatingToolWindowIsNotListed() => Contract(async test =>
    {
        RequireEnglish(test);
        await test.Ok(new ToolwindowShow(FloatingWindow));
        await test.Ok(new WindowActivate(FloatingWindow));
        await test.Ok(new ExecuteCommand("Window.Float"));

        try
        {
            var blocked = await test.Try(new ExecuteCommand("File.OpenFile"));
            test.Check(blocked.ErrorCode == "dialog_blocked", $"File.OpenFile opens its dialog: {blocked.Short()}");
            var dialogs = (await test.Ok(new DialogList())).Items();

            foreach (var dialog in dialogs)
            {
                var cancel = dialog.Items("buttons")
                    .FirstOrDefault(button => button.GetString("name") == "Cancel");

                if (cancel is not null)
                {
                    await test.Ok(new DialogRespond(dialog.RequiredText("dialogId"), cancel.RequiredText("buttonId")));
                }
            }

            test.Check(
                dialogs.Count == 1,
                "Only Open File is a dialog, but these are listed: "
                    + string.Join(", ", dialogs.Select(dialog => dialog.GetString("title"))));
        }
        finally
        {
            await test.Client.AnswerDialogsAsync(cleanup: true);
            await test.Try(new WindowActivate(FloatingWindow));
            await test.Try(new ExecuteCommand("Window.Dock"));
        }
    });
}
