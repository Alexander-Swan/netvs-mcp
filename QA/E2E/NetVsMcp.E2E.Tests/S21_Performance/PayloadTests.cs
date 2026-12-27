namespace NetVsMcp.E2E.Tests.S21_Performance;

/// <summary>Checks the data that the performance cases of this area only measure.</summary>
public sealed class PayloadTests(RunFixture fixture) : QaSuite(fixture)
{
    /// <summary>Documents, search results, evaluations and tracepoint messages of every size, once each.</summary>
    /// <remarks>Verified by: The files and values the test made itself.</remarks>
    [QaCase("S21-005", "Large payloads are complete or say that they are cut", Priority.P1, Fixture.Full,
        Tools = "debug_eval_many document_read find_in_files tracepoint_data")]
    public Task LargePayloadsAreComplete() => Contract(test => new Measurements(test).ReadCompletePayloads());

    [QaCase("S21-006", "The Release host starts, answers and ends", Priority.P1, Fixture.Full)]
    public Task ReleaseHostStartsAndAnswers() => Contract(test => new Measurements(test).StartHost());
}
