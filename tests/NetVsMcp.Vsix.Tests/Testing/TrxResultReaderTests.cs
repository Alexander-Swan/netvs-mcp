using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using NetVsMcp.Vsix.Capabilities.Testing;
using TestResultInfo = NetVsMcp.Vsix.Capabilities.Projects.TestResultInfo;

namespace NetVsMcp.Vsix.Tests.Testing;

public class TrxResultReaderTests
{
    [Fact]
    public void PreservesParameterizedCaseIdentityAndFailureEvidence()
    {
        var document = XDocument.Parse("""
            <TestRun xmlns="urn:trx"><Results>
              <UnitTestResult testId="case-1" executionId="run-1" testName="Theory(value: 1)" outcome="Failed" duration="00:00:00.01">
                <Output><ErrorInfo><Message>Expected 2</Message><StackTrace>at Fixture.Theory():line 8</StackTrace></ErrorInfo></Output>
              </UnitTestResult>
              <UnitTestResult testId="case-2" executionId="run-2" testName="Theory(value: 2)" outcome="Passed" />
            </Results></TestRun>
            """);
        var results = TrxResultReader.Read(document).ToArray();
        Assert.Equal(2, results.Length);
        Assert.Equal("case-1", results[0].TestId);
        Assert.Equal("run-1", results[0].ExecutionId);
        Assert.Equal("Theory(value: 1)", results[0].Name);
        Assert.Contains("line 8", results[0].StackTrace);
        Assert.Equal("testsFailed", TrxResultReader.Classify(1, results));
    }

    [Theory]
    [InlineData(0, null, "noTests")]
    [InlineData(1, null, "runnerFailed")]
    [InlineData(0, "Passed", "completed")]
    [InlineData(1, "Passed", "runnerFailed")]
    [InlineData(1, "Failed", "testsFailed")]
    [InlineData(0, "Aborted", "incomplete")]
    public void SeparatesRunnerFailureFromTestFailureAndNoMatchingCases(int exit, string? outcome, string expected)
    {
        var results = outcome is null ? Array.Empty<TestResultInfo>() : new[] { new TestResultInfo("test", outcome, null, null) };
        Assert.Equal(expected, TrxResultReader.Classify(exit, results));
    }

    [Fact]
    public void EveryResultFileOfARunIsRead()
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"netvsmcp-trx-{Guid.NewGuid():N}")).FullName;
        try
        {
            Assert.Empty(TrxResultReader.ReadAll(folder, out _));
            foreach (var (framework, outcome) in new[] { ("net10.0", "Passed"), ("net472", "Failed") })
                File.WriteAllText(Path.Combine(folder, $"run_{framework}_20270101.trx"),
                    $"""<TestRun xmlns="urn:trx"><Results><UnitTestResult testId="case-1" testName="Runs" outcome="{outcome}" /></Results></TestRun>""");

            var results = TrxResultReader.ReadAll(folder, out var unreadable);
            Assert.Equal(0, unreadable);

            Assert.Equal(new[] { "Passed", "Failed" }, results.Select(r => r.Outcome));
            Assert.Equal("testsFailed", TrxResultReader.Classify(1, results));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Theory]
    [InlineData("")]
    [InlineData("<TestRun xmlns=\"urn:trx\"><Results>")]
    public void AnUnreadableResultFileDoesNotLoseTheOthers(string broken)
    {
        var folder = Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), $"netvsmcp-trx-{Guid.NewGuid():N}")).FullName;
        try
        {
            File.WriteAllText(Path.Combine(folder, "run_net10.0.trx"), broken);
            File.WriteAllText(Path.Combine(folder, "run_net472.trx"),
                """<TestRun xmlns="urn:trx"><Results><UnitTestResult testId="case-1" testName="Runs" outcome="Passed" /></Results></TestRun>""");

            var results = TrxResultReader.ReadAll(folder, out var unreadable);

            Assert.Equal("Runs", Assert.Single(results).Name);
            Assert.Equal(1, unreadable);
            Assert.Equal("incomplete", TrxResultReader.Classify(0, results, unreadable));
            Assert.Equal("incomplete", TrxResultReader.Classify(1, results, unreadable));
        }
        finally { Directory.Delete(folder, recursive: true); }
    }

    [Fact]
    public void SkippedTestsAreReportedAsSkippedAndDoNotMakeARunIncomplete()
    {
        var results = TrxResultReader.Read(XDocument.Parse("""
            <TestRun xmlns="urn:trx"><Results>
              <UnitTestResult testId="case-1" testName="Runs" outcome="Passed" />
              <UnitTestResult testId="case-2" testName="IsSkipped" outcome="NotExecuted" />
            </Results></TestRun>
            """));
        Assert.Equal(new[] { "Passed", "Skipped" }, results.Select(r => r.Outcome));
        Assert.Equal("completed", TrxResultReader.Classify(0, results));
    }
}
