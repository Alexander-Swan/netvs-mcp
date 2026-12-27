using System.Text.Json;
using NetVsMcp.E2E.Infrastructure.Checks;

namespace NetVsMcp.E2E.Infrastructure.Tests.Checks;

/// <summary>The C# checks judge recorded and corrupted replies exactly as the Python evaluator did.</summary>
public sealed class CheckParityTests
{
    private const string CorpusVariable = "NETVSMCP_E2E_CHECK_CORPUS";

    [Fact]
    public void VerdictsMatchTheReferenceEvaluator()
    {
        var corpus = Environment.GetEnvironmentVariable(CorpusVariable);
        Assert.SkipWhen(string.IsNullOrEmpty(corpus), $"Set {CorpusVariable} to the reference corpus.");
        var differences = new List<string>();
        var verdicts = 0;

        foreach (var line in File.ReadLines(corpus!))
        {
            using var document = JsonDocument.Parse(line);
            var row = document.RootElement;
            var text = row.GetProperty("text").GetString()!;
            var succeeded = row.GetProperty("ok").GetBoolean();

            foreach (var (check, holds) in row.GetProperty("checks").EnumerateArray().Zip(
                row.GetProperty("holds").EnumerateArray()))
            {
                verdicts++;
                var actual = ReplyCheck.Evaluate([check.GetString()!], succeeded, text).Count == 0;

                if (actual != holds.GetBoolean())
                {
                    differences.Add(
                        $"{row.GetProperty("case")} step {row.GetProperty("step")} {row.GetProperty("kind")}: "
                        + $"'{check}' reference={holds} actual={actual} text={text[..Math.Min(200, text.Length)]}");
                }
            }
        }

        TestContext.Current.TestOutputHelper?.WriteLine($"{verdicts} verdicts, {differences.Count} differences");
        Assert.True(verdicts > 0, "The corpus is empty.");

        Assert.True(
            differences.Count == 0,
            $"{differences.Count} of {verdicts} differ:\n" + string.Join('\n', differences.Take(25)));
    }
}
