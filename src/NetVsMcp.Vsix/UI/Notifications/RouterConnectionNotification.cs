using NetVsMcp.Vsix.Routing;
namespace NetVsMcp.Vsix.UI.Notifications;

// Routine election/reconnection belongs in the status item, not a startup-failure infobar.
internal sealed class RouterConnectionNotification : IBrokerNotificationService
{
    private volatile int issue = -1;
    public BrokerConnectivityIssue? Issue => issue < 0 ? null : (BrokerConnectivityIssue)issue;
    public void Show(BrokerConnectivityIssue value) => issue = (int)value;
    public void Clear() => issue = -1;
}
