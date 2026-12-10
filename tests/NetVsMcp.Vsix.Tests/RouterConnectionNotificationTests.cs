namespace NetVsMcp.Vsix.Tests;

public sealed class RouterConnectionNotificationTests
{
    [Fact]
    public void RouterConnectionStateCanRecoverWithoutAnInstallationPrompt()
    {
        var notification = new RouterConnectionNotification();
        Assert.Null(notification.Issue);
        foreach (var issue in new[] { BrokerConnectivityIssue.NotRunning, BrokerConnectivityIssue.UpdateRequired })
        {
            notification.Show(issue);
            Assert.Equal(issue, notification.Issue);
            notification.Clear();
            Assert.Null(notification.Issue);
        }
    }
}
