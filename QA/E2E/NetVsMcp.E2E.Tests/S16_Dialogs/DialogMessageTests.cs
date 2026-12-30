using NetVsMcp.E2E.Infrastructure.Tools;

namespace NetVsMcp.E2E.Tests.S16_Dialogs;

/// <summary>What the message of a dialog holds. In the contract solution.</summary>
public sealed class DialogMessageTests(RunFixture fixture) : QaSuite(fixture)
{
    private const int LongestMessage = 2_000;

    [QaCase("S16-C003", "Dialogs: the message holds no list contents and is limited", Priority.P1, Fixture.Contracts,
        Tools = "debug_status dialog_list dialog_respond execute_command")]
    public Task TheMessageHoldsNoListContents() => Contract(async test =>
    {
        RequireEnglish(test);
        var blocked = await test.Try(new ExecuteCommand("Debug.AttachtoProcess"));

        try
        {
            test.Check(blocked.ErrorCode == "dialog_blocked", $"Attach to Process opens: {blocked.Short()}");

            // The dialog fills its list of processes after it opened.
            await Task.Delay(TimeSpan.FromSeconds(3));
            var listed = await test.Try(new DialogList());
            var status = await test.Try(new DebugStatus());
            var dialog = listed.Value.Items().Single();
            var message = dialog.GetString("message") ?? "";

            test.Check(message.Length <= LongestMessage, $"The message has {message.Length} characters.");
            test.Check(message.Length > 0, "The dialog's own texts are still in the message.");

            foreach (var reply in new[] { blocked, listed, status })
            {
                test.Check(
                    !reply.Text.Contains(".exe", StringComparison.OrdinalIgnoreCase),
                    $"A reply of {reply.Text.Length} characters names processes of the list.");
            }

            var cancel = dialog.Items("buttons").Single(button => button.GetString("name") == "Cancel");

            await test.Ok(new DialogRespond(dialog.RequiredText("dialogId"), cancel.RequiredText("buttonId")));
        }
        finally
        {
            await test.Client.AnswerDialogsAsync(cleanup: true);
        }
    });
}
