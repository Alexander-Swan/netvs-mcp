using NetVsMcp.Vsix.Routing;

namespace NetVsMcp.Vsix.Interfaces;

internal interface IBrokerNotificationService
{
    void Show(BrokerConnectivityIssue issue);

    void Clear();
}
