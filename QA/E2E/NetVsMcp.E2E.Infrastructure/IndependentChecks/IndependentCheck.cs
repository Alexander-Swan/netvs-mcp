using NetVsMcp.E2E.Infrastructure.Tools;
using System.Xml.Linq;

namespace NetVsMcp.E2E.Infrastructure.IndependentChecks;

/// <summary>
/// Judges a case by facts the tools under test did not supply: files, processes, records of the fixture programs. It
/// runs
/// alongside the steps and before cleanup, and has to prove something: an independent check that observed nothing
/// blocks its case.
/// </summary>
internal abstract class IndependentCheck(TestCase test)
{
    private readonly List<object> _proofs = [];

    public IReadOnlyList<object> Proofs => _proofs;

    protected TestCase Test => test;

    public virtual Task Start() => Task.CompletedTask;

    public virtual Task BeforeStep(int number, StepSpec step) => Task.CompletedTask;

    public virtual Task AfterStep(int number, StepSpec step, ToolReply? reply) => Task.CompletedTask;

    public virtual Task Finish() => Task.CompletedTask;

    protected void Proven(object observed) => _proofs.Add(observed);

    /// <summary>The reply of the step that just ran, without its wrapper, and the arguments that were sent.</summary>
    protected object? Result => test.LastCall.Reply.Value;

    protected Dictionary<string, object?> Sent => test.LastCall.Arguments;

    /// <summary>A further read through the server, for state that only Visual Studio holds.</summary>
    protected Task<object?> Read(string tool, object? arguments = null) => test.Client.ReadAsync(tool, arguments);

    protected Task<object?> Read(ToolCall call) => Read(call.Tool, call.Arguments);

    protected async Task<string> ReadBuffer(string path) =>
        Sources.Normalize((await Read(new DocumentRead(path))).GetString("text")!);

    protected IEnumerable<CompletedCall> CallsOf(string tool) => test.Calls.Where(call => call.Tool == tool);

    protected string PathOf(string path) => test.Run.Files.PathOf(path);

    protected string Source(string path) => Sources.Normalize(SharedFile.ReadAllText(PathOf(path)));

    protected string[] SourceLines(string path) => Source(path).TrimEnd('\n').Split('\n');

    /// <summary>Where a name is used in source lines, as <c>line:column</c>. Comments do not count.</summary>
    protected static string[] Uses(string[] lines, string name, string comment) =>
        [.. lines.SelectMany((line, index) =>
            Regex.Matches(line.Split(comment)[0], $@"\b{Regex.Escape(name)}\b")
                .Select(match => $"{index + 1}:{match.Index + 1}"))];

    /// <summary>A <c>${fx.*}</c> value of the case.</summary>
    protected string Value(string name) => test.Resolve($"${{fx.{name}}}");

    protected static bool Same(object? left, object? right) => JsonValue.AreEqual(left, right);

    protected static void Require(bool condition, string message)
    {
        if (!condition)
        {
            throw new StepFailedException("Independent check: " + message);
        }
    }

    protected static T Require<T>(T? value, string message) where T : class
    {
        Require(value is not null, message);

        return value!;
    }
}

/// <summary>
/// Reads the state again through the server under test, because only Visual Studio holds it. This finds a tool that
/// reports a change it did not make, but not a wrong answer that two tools share.
/// </summary>
internal abstract class ReadBackCheck(TestCase test) : IndependentCheck(test);

/// <summary>Reads the fixture's own files, without Visual Studio.</summary>
internal static class Sources
{
    public static string Normalize(string text) => text.Replace("\r\n", "\n").Replace('\r', '\n');

    public static string Slashes(string path) => path.Replace('\\', '/');

    /// <summary>An attribute of every element with this name, in document order.</summary>
    public static string[] Attributes(string path, string element, string attribute = "Include") =>
        [.. SharedFile.LoadXml(path).Descendants()
            .Where(node => node.Name.LocalName == element)
            .Select(node => (string?)node.Attribute(attribute))
            .OfType<string>()];

    /// <summary>The version of every package a project references.</summary>
    public static Dictionary<string, string?> Packages(string project) => SharedFile.LoadXml(project).Descendants()
        .Where(element => element.Name.LocalName == "PackageReference")
        .ToDictionary(
            element => (string)element.Attribute("Include")!,
            element =>
                (string?)element.Attribute("Version")
                    ?? element.Elements()
                        .FirstOrDefault(node => node.Name.LocalName == "Version")?.Value);

    /// <summary>The 1-based line that carries a <c>QA:</c> marker.</summary>
    public static int Marker(string[] lines, string name) =>
        Array.FindIndex(lines, line => Regex.IsMatch(line, $@"QA:(?:\w+,)*{name}\b")) is var index and >= 0
            ? index + 1
            : throw new InvalidDataException($"Marker {name} is missing.");
}

/// <summary>
/// The case's own fixture steps are its independent check. At least one of them must have compared something.
/// </summary>
internal sealed class RecordedFactsCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Finish()
    {
        foreach (var step in Test.Results.Where(result => result.Tool == StepSpec.Fixture && result.Status == "pass"))
        {
            Proven(step);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// The case names an independent record that nobody has written yet, so its reply checks alone cannot pass it.
/// </summary>
internal sealed class NotPortedCheck(TestCase test) : IndependentCheck(test)
{
    public override Task Start() => throw new BlockedException("blocked: not ported (independent record)");
}
