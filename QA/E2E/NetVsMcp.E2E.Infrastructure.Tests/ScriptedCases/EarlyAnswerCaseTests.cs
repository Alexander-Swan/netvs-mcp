using NetVsMcp.E2E.Tests.S05_Navigation;

namespace NetVsMcp.E2E.Infrastructure.Tests.ScriptedCases;

/// <summary>The case that asks for references while the solution still loads.</summary>
public sealed class EarlyAnswerCaseTests : OfflineRun
{
    /// <summary>The first answer decides, also when a later one is right.</summary>
    [Theory]
    [InlineData(true, """{"symbol":null,"references":[]}""", false)]
    [InlineData(false, "\"The solution is still loading.\"", true)]
    [InlineData(true, """{"references":["Program.cs:1:1"]}""", true)]
    public async Task EarlyReferencesAreRightOrRefused(bool succeeds, string first, bool passes)
    {
        var early = true;
        Studio.Answer("solution_open", _ => (early = true, "{}"));

        Studio.Answer("code_find_references", _ =>
        {
            var answer = early ? (succeeds, first) : (true, """{"references":["Program.cs:1:1"]}""");
            early = false;

            return answer;
        });

        var failure = await RunCaseAsync(test => SymbolTests.AskEarly(new ContractSteps(test)));

        if (passes)
        {
            Assert.Null(failure);
        }
        else
        {
            Assert.Contains("the first answer has the references or is an error", failure);
        }
    }
}
