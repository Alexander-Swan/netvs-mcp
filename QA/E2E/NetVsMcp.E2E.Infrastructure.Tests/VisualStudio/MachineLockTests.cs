namespace NetVsMcp.E2E.Infrastructure.Tests.VisualStudio;

/// <summary>Two runs never work at the same time.</summary>
public sealed class MachineLockTests : IDisposable
{
    private readonly string _folder = Directory.CreateTempSubdirectory("netvs-e2e-").FullName;

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void OnlyOneRunHoldsTheLock()
    {
        var path = Path.Combine(_folder, "lock");

        using (MachineLock.Acquire(path))
        {
            Assert.Throws<BlockedException>(() => MachineLock.Acquire(path));
        }

        MachineLock.Acquire(path).Dispose();
    }
}
