using NetVsMcp.Contracts;
using NetVsMcp.Contracts.Tools;

namespace NetVsMcp.Broker.Services;

[AttributeUsage(AttributeTargets.Method, Inherited = false, AllowMultiple = false)]
internal sealed class BrokerToolMetadataAttribute : Attribute
{
    public BrokerToolMetadataAttribute(
        BrokerToolCategory category,
        bool requiresVisualStudioSession = true)
    {
        Category = category;
        RequiresVisualStudioSession = requiresVisualStudioSession;
    }

    public BrokerToolCategory Category { get; }

    public bool RequiresVisualStudioSession { get; }

    public bool CompactOutput { get; set; }
}
