using System;
using NetVsMcp.Vsix.Sessions;

namespace NetVsMcp.Vsix.Interfaces;

internal interface IVisualStudioStateChangeMonitor
{
    event EventHandler<VisualStudioStateChangedEventArgs>? StateChanged;
}
