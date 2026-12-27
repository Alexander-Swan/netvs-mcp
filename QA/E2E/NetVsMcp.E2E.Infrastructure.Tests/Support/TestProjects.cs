using System.Reflection;

namespace NetVsMcp.E2E.Infrastructure.Tests.Support;

/// <summary>The projects of the live tests, for the tests that read their code.</summary>
internal static class TestProjects
{
    /// <summary>The assembly with the cases.</summary>
    public static Assembly CaseAssembly => typeof(NetVsMcp.E2E.Tests.Smoke.SmokeTests).Assembly;

    public static string Cases => PathOf("NetVsMcp.E2E.Tests");
    public static string Infrastructure => PathOf("NetVsMcp.E2E.Infrastructure");
    public static string SelfTests => PathOf("NetVsMcp.E2E.Infrastructure.Tests");

    /// <summary>The C# files of a project, without those the build writes.</summary>
    public static IEnumerable<string> SourceFiles(string project) =>
        Directory.EnumerateFiles(project, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains(@"\bin\") && !file.Contains(@"\obj\"));

    private static string PathOf(string name) => Path.Combine(RunSettings.Repository, "QA", "E2E", name);
}
