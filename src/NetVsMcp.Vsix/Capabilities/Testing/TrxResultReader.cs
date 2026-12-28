using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using TestResultInfo = NetVsMcp.Vsix.Capabilities.Projects.TestResultInfo;

namespace NetVsMcp.Vsix.Capabilities.Testing;

internal static class TrxResultReader
{
    public static IReadOnlyCollection<TestResultInfo> Read(XDocument document) => document.Descendants()
        .Where(element => element.Name.LocalName == "UnitTestResult")
        .Select(element => new TestResultInfo(
            element.Attribute("testName")?.Value ?? element.Attribute("testId")?.Value ?? "Unknown",
            Outcome(element.Attribute("outcome")?.Value), element.Attribute("duration")?.Value,
            element.Descendants().FirstOrDefault(child => child.Name.LocalName == "Message")?.Value,
            element.Attribute("testId")?.Value, element.Attribute("executionId")?.Value,
            element.Descendants().FirstOrDefault(child => child.Name.LocalName == "StackTrace")?.Value)).ToArray();

    // dotnet test writes a skipped test to the TRX file as NotExecuted.
    private static string Outcome(string? value) =>
        string.Equals(value, "NotExecuted", StringComparison.OrdinalIgnoreCase) ? "Skipped" : value ?? "Unknown";

    public static string Classify(int exitCode, IReadOnlyCollection<TestResultInfo> results)
    {
        if (results.Any(r => string.Equals(r.Outcome, "Failed", StringComparison.OrdinalIgnoreCase))) return "testsFailed";
        if (exitCode != 0) return "runnerFailed";
        if (results.Count == 0) return "noTests";
        if (results.Any(r => !string.Equals(r.Outcome, "Passed", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(r.Outcome, "Skipped", StringComparison.OrdinalIgnoreCase))) return "incomplete";
        return "completed";
    }
}
