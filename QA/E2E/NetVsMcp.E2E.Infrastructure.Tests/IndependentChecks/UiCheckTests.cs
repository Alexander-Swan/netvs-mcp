namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>Elements, compared with when the program showed them.</summary>
public sealed class UiCheckTests : IndependentCheckRun
{
    [Fact]
    public async Task ALateElementCannotBeFoundBeforeItIsShown()
    {
        async Task Steps(TestCase test, DateTime shown)
        {
            test.Values["appPid"] = 71L;
            File.Delete(Run.Files.PathOf("QaWpf/oracle-wpf-71.jsonl"));
            Write("QaWpf/oracle-wpf-71.jsonl", new { kind = "late-shown", utc = shown.ToString("O") });
            await Ok(test, "ui_wait_for_element");
            await Ok(test, "ui_wait_for_element");
        }

        await Accepts(test => Steps(test, DateTime.UtcNow), typeof(LateElementCheck));

        await Rejects(
            "before the element was shown",
            test => Steps(test, DateTime.UtcNow.AddMinutes(1)),
            typeof(LateElementCheck));
    }
}
