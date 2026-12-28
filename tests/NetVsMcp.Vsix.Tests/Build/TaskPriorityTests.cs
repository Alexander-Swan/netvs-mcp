using EnvDTE;
using Microsoft.VisualStudio.Shell;
using NetVsMcp.Vsix.Capabilities.Build;

namespace NetVsMcp.Vsix.Tests.Build;

public class TaskPriorityTests
{
    [Fact]
    public void BothKindsOfTaskNameTheirPriorityAlike()
    {
        Assert.Equal("High", TaskListItemInfo.PriorityName(vsTaskPriority.vsTaskPriorityHigh));
        Assert.Equal("Medium", TaskListItemInfo.PriorityName(vsTaskPriority.vsTaskPriorityMedium));
        Assert.Equal("Low", TaskListItemInfo.PriorityName(vsTaskPriority.vsTaskPriorityLow));
        Assert.Equal("High", TaskListItemInfo.PriorityName(TaskPriority.High));
        Assert.Equal("Medium", TaskListItemInfo.PriorityName(TaskPriority.Normal));
        Assert.Equal("Low", TaskListItemInfo.PriorityName(TaskPriority.Low));
    }
}
