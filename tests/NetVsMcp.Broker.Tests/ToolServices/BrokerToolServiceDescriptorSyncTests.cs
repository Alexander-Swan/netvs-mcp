using System.Reflection;
using ModelContextProtocol.Server;
using NetVsMcp.Broker.Core.ToolServices;

namespace NetVsMcp.Broker.Tests.ToolServices;

/// <summary>
/// Ensures the reflected <c>get_help</c> catalog stays aligned with the method-level MCP and
/// broker-specific metadata attributes on <c>BrokerToolService</c>.
/// </summary>
public sealed class BrokerToolServiceDescriptorSyncTests
{
    private static IReadOnlyCollection<string> AttributedToolNames()
    {
        return BrokerToolService.ToolMethods
            .Select(method => method.GetCustomAttribute<McpServerToolAttribute>())
            .Where(attribute => attribute is not null)
            .Select(attribute => attribute!.Name)
            .Where(name => !string.IsNullOrEmpty(name))
            .Select(name => name!)
            .ToArray();
    }

    private static IReadOnlyCollection<string> ToolDescriptorNames()
    {
        var field = typeof(BrokerToolService).GetField(
            "ToolDescriptors",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.NotNull(field);

        var descriptors = (Array?)field!.GetValue(null);
        Assert.NotNull(descriptors);

        var nameProperty = descriptors!
            .GetType()
            .GetElementType()!
            .GetProperty("Name");
        Assert.NotNull(nameProperty);

        return descriptors
            .Cast<object>()
            .Select(descriptor => (string)nameProperty!.GetValue(descriptor)!)
            .ToArray();
    }

    [Fact]
    public void EveryMcpServerToolMethod_HasAToolDescriptorsEntry()
    {
        var attributed = AttributedToolNames();
        var descriptors = ToolDescriptorNames().ToHashSet(StringComparer.Ordinal);

        var missing = attributed.Where(name => !descriptors.Contains(name)).ToArray();

        Assert.True(
            missing.Length == 0,
            $"[McpServerTool] method(s) with no matching ToolDescriptors entry: {string.Join(", ", missing)}. " +
            "Add an entry to BrokerToolService.ToolDescriptors so get_help lists it correctly.");
    }

    [Fact]
    public void EveryToolDescriptorsEntry_HasAnMcpServerToolMethod()
    {
        var attributed = AttributedToolNames().ToHashSet(StringComparer.Ordinal);
        var descriptors = ToolDescriptorNames();

        var stale = descriptors.Where(name => !attributed.Contains(name)).ToArray();

        Assert.True(
            stale.Length == 0,
            $"ToolDescriptors entry/entries with no matching [McpServerTool] method: {string.Join(", ", stale)}. " +
            "Remove the stale entry, or rename it to match the method's [McpServerTool(Name = \"...\")] attribute.");
    }

    [Fact]
    public void ToolDescriptors_HasNoDuplicateNames()
    {
        var descriptors = ToolDescriptorNames();
        var duplicates = descriptors
            .GroupBy(name => name, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        Assert.True(
            duplicates.Length == 0,
            $"ToolDescriptors has duplicate entries: {string.Join(", ", duplicates)}.");
    }

    [Fact]
    public void McpServerToolMethods_HaveNoDuplicateNames()
    {
        var names = AttributedToolNames();
        var duplicates = names
            .GroupBy(name => name, StringComparer.Ordinal)
            .Where(group => group.Count() > 1)
            .Select(group => group.Key)
            .ToArray();

        Assert.True(
            duplicates.Length == 0,
            $"Multiple [McpServerTool] methods share the same Name: {string.Join(", ", duplicates)}.");
    }

    [Fact]
    public void EveryMcpServerToolMethod_HasBrokerToolMetadata()
    {
        var missing = BrokerToolService.ToolMethods
            .Where(method => method.GetCustomAttribute<McpServerToolAttribute>() is not null)
            .Where(method => method.GetCustomAttribute<BrokerToolMetadataAttribute>() is null)
            .Select(method => method.Name)
            .ToArray();

        Assert.True(
            missing.Length == 0,
            $"[McpServerTool] method(s) with no matching [BrokerToolMetadata]: {string.Join(", ", missing)}.");
    }

    /// <summary>
    /// Clients run read-only tools in parallel and without asking. These open, close or navigate documents, evaluate
    /// expressions that can assign or call methods, build, or stop a build.
    /// </summary>
    [Theory]
    [InlineData("build_cancel")]
    [InlineData("code_go_to_definition")]
    [InlineData("debug_eval_many")]
    [InlineData("debug_evaluate")]
    [InlineData("debug_hot_reload_apply")]
    [InlineData("debug_wait_for_break")]
    [InlineData("document_close")]
    [InlineData("open_relevant_files")]
    [InlineData("symbol_context")]
    [InlineData("test_discover")]
    public void ToolsThatChangeState_AreNotReadOnly(string name)
    {
        Assert.False(BrokerToolService.DiscoveryDescriptors.Single(tool => tool.Name == name).ReadOnly);
    }

    [Theory]
    [InlineData("netvs_doctor", "successful ones included", "omitted")]
    [InlineData("diagnostics_binding_errors", "metadata.matches", "grouped")]
    [InlineData("test_debug", "processId", "runId/outcome/backend")]
    [InlineData("test_debug", "metadata.nextActions", "testHost/testRunner")]
    public void Description_NamesTheFieldsOfTheReply(string name, string present, string absent)
    {
        var description = BrokerToolService.DiscoveryDescriptors.Single(tool => tool.Name == name).Description;

        Assert.Contains(present, description);
        Assert.DoesNotContain(absent, description);
    }

    [Fact]
    public void DocumentClose_IsDestructive()
    {
        // With policy=discard it drops unsaved edits.
        Assert.True(BrokerToolService.DiscoveryDescriptors.Single(tool => tool.Name == "document_close").Destructive);
    }

    [Fact]
    public void ReadOnlyTools_AreNotDestructive()
    {
        Assert.DoesNotContain(BrokerToolService.DiscoveryDescriptors, tool => tool.ReadOnly && tool.Destructive);
    }
}
