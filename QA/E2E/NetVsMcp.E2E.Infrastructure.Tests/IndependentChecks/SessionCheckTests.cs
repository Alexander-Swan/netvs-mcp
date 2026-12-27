namespace NetVsMcp.E2E.Infrastructure.Tests.IndependentChecks;

/// <summary>Logs and the copies of the solution.</summary>
public sealed class SessionCheckTests : IndependentCheckRun
{
    [Fact]
    public async Task ALogLineHasToBeInTheFileAndSevereEnough()
    {
        var log = Run.Evidence.PathOf("log.jsonl");

        await File.WriteAllTextAsync(
            log,
            "{\"level\":\"Warning\"}\n{\"level\":\"Info\"}\n",
            TestContext.Current.CancellationToken);

        Task Steps(TestCase test) => Ok(test, "vs_get_logs");
        Studio.Answer("vs_get_logs", Json.Write(new[] { new { path = log, text = "{\"level\":\"Warning\"}" } }));
        await Accepts(Steps, typeof(LogLinesCheck));
        Studio.Answer("vs_get_logs", Json.Write(new[] { new { path = log, text = "{\"level\":\"Error\"}" } }));
        await Rejects("not in the log file", Steps, typeof(LogLinesCheck));
        Studio.Answer("vs_get_logs", Json.Write(new[] { new { path = log, text = "{\"level\":\"Info\"}" } }));
        await Rejects("below the requested severity", Steps, typeof(LogLinesCheck));
    }

    [Fact]
    public async Task ASearchFindsTheMarkerOfItsOwnCopy()
    {
        Task Steps(TestCase test, string text)
        {
            Studio.Answer(
                "find_in_files",
                Json.Write(
                    new[] { new { matchText = "qa-multi-marker", position = "QaConsole/Marker.txt:1:1", text } }));

            return Ok(test, "find_in_files", new { query = "qa-multi-marker", sessionId = "${run.sessionA}" });
        }

        await Accepts(test => Steps(test, "qa-multi-marker-1"), typeof(CopyMarkersCheck));

        await Rejects(
            "on disk [qa-multi-marker-1]",
            test => Steps(test, "qa-multi-marker-2"),
            typeof(CopyMarkersCheck));
    }
}
