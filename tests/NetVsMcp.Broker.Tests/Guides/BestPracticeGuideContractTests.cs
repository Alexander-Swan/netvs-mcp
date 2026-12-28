using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Core.ToolServices;
using NetVsMcp.Broker.Services;

namespace NetVsMcp.Broker.Tests.Guides;

public sealed class BestPracticeGuideContractTests
{
    [Fact]
    public void JsonInvocationExamplesUseExistingToolsAndParameterNames()
    {
        var methods = BrokerToolService.ToolMethods
            .Select(method => (Method: method, Tool: method.GetCustomAttribute<McpServerToolAttribute>()))
            .Where(entry => entry.Tool is not null)
            .ToDictionary(entry => entry.Tool!.Name!, entry => entry.Method);
        var catalog = new BestPracticeGuideCatalog();
        var problems = new List<string>();
        var examples = 0;
        foreach (var guide in catalog.List().Guides)
        foreach (var file in guide.Files)
        {
            var read = catalog.Read(guide.Name, file.Path);
            Assert.True(read.Success);
            var text = read.Value!.Content!.Text;
            foreach (Match match in Regex.Matches(text, @"\b(?<tool>[a-z][a-z0-9_]+)\(\s*(?=\{)"))
            {
                var tool = match.Groups["tool"].Value;
                if (!methods.TryGetValue(tool, out var method))
                {
                    problems.Add($"{file.Path}: unknown tool {tool}");
                    continue;
                }
                var reader = new Utf8JsonReader(Encoding.UTF8.GetBytes(text[(match.Index + match.Length)..]));
                using var args = JsonDocument.ParseValue(ref reader);
                var parameters = method.GetParameters().Where(p => p.ParameterType != typeof(CancellationToken)).ToArray();
                var supplied = args.RootElement.EnumerateObject().Select(p => p.Name).ToHashSet(StringComparer.Ordinal);
                foreach (var name in supplied)
                    if (!parameters.Any(p => p.Name == name)) problems.Add($"{file.Path}: {tool} has no parameter {name}");
                foreach (var parameter in parameters.Where(p => !p.IsOptional))
                    if (!supplied.Contains(parameter.Name!)) problems.Add($"{file.Path}: {tool} requires {parameter.Name}");
                examples++;
            }
        }
        Assert.True(examples > 100, $"Only {examples} examples were checked.");
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void MarkdownLinksResolveToPublishedGuideFiles()
    {
        var catalog = new BestPracticeGuideCatalog();
        var published = catalog.List().Guides.SelectMany(g => g.Files.Select(f => f.Path)).ToHashSet(StringComparer.Ordinal);
        var problems = new List<string>();
        foreach (var guide in catalog.List().Guides)
        foreach (var file in guide.Files)
        {
            var text = catalog.Read(guide.Name, file.Path).Value!.Content!.Text;
            foreach (Match match in Regex.Matches(text, @"\[[^\]]+\]\((?<path>[^)]+\.md)(?:#[^)]*)?\)"))
            {
                var target = match.Groups["path"].Value;
                if (Uri.TryCreate(target, UriKind.Absolute, out _)) continue;
                var root = Path.GetFullPath(Path.Combine(Path.GetTempPath(), "netvsmcp-guide-link-root"));
                var resolved = Path.GetFullPath(Path.Combine(root, Path.GetDirectoryName(file.Path)!, target));
                var relative = Path.GetRelativePath(root, resolved).Replace('\\', '/');
                if (!published.Contains(relative)) problems.Add($"{file.Path}: unpublished link {target}");
            }
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }
}
