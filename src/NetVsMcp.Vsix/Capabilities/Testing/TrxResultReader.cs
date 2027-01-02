using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using TestResultInfo = NetVsMcp.Vsix.Capabilities.Projects.TestResultInfo;

namespace NetVsMcp.Vsix.Capabilities.Testing;

internal static class TrxResultReader
{
    /// <summary>Reads every result file of a run. Each project and each of its target frameworks writes one.</summary>
    /// <param name="unreadable">The number of files that a killed runner, for example, left empty or incomplete.</param>
    public static IReadOnlyCollection<TestResultInfo> ReadAll(string directory, out int unreadable)
    {
        var results = new List<TestResultInfo>();
        unreadable = 0;
        foreach (var path in Directory.GetFiles(directory, "*.trx").OrderBy(path => path, StringComparer.OrdinalIgnoreCase))
        {
            try { results.AddRange(Read(XDocument.Load(path))); }
            catch (Exception ex) when (ex is XmlException or IOException) { unreadable++; }
        }

        return results;
    }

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

    public static string Classify(int exitCode, IReadOnlyCollection<TestResultInfo> results, int unreadable = 0)
    {
        if (unreadable > 0) return "incomplete";
        if (results.Any(r => string.Equals(r.Outcome, "Failed", StringComparison.OrdinalIgnoreCase))) return "testsFailed";
        if (exitCode != 0) return "runnerFailed";
        if (results.Count == 0) return "noTests";
        if (results.Any(r => !string.Equals(r.Outcome, "Passed", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(r.Outcome, "Skipped", StringComparison.OrdinalIgnoreCase))) return "incomplete";
        return "completed";
    }
}
