using System;
using System.Threading;
using EnvDTE;
using Microsoft.VisualStudio.Shell;
using Task = System.Threading.Tasks.Task;
using NetVsMcp.Vsix.Sessions;

namespace NetVsMcp.Vsix.Interfaces;

internal interface IVisualStudioStateChangeMonitor
{
    event EventHandler<VisualStudioStateChangedEventArgs>? StateChanged;
}
