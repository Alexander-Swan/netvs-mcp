using System.Threading;
using System.Threading.Tasks;

namespace NetVsMcp.Vsix.Interfaces;

internal interface IBrokerConnectionFactory
{
    Task<IBrokerConnection> ConnectAsync(CancellationToken cancellationToken);
}
