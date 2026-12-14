using System.Threading;
using System.Threading.Tasks;
using NetVsMcp.Vsix.Sessions;

namespace NetVsMcp.Vsix.Interfaces;

internal interface IVisualStudioSessionSnapshotProvider
{
    Task<VsSessionSnapshot> CaptureAsync(CancellationToken cancellationToken);
}
