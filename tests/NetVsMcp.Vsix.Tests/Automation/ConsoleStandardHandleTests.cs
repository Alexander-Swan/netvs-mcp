using System;
using System.Runtime.InteropServices;
using NetVsMcp.Vsix.Capabilities.Automation;

namespace NetVsMcp.Vsix.Tests.Automation;

[CollectionDefinition("Console standard handles", DisableParallelization = true)]
public sealed class ConsoleStandardHandleCollection { }

[Collection("Console standard handles")]
public sealed class ConsoleStandardHandleTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ConsoleOperationRestoresHostInputEvenWhenItFails(bool fails)
    {
        var original = GetStdHandle(-10);
        try
        {
            try
            {
                using var saved = new ConsoleStandardHandles();
                Assert.True(SetStdHandle(-10, new IntPtr(-1)));
                if (fails) throw new InvalidOperationException("Console operation failed");
            }
            catch (InvalidOperationException) when (fails) { }
            Assert.Equal(original, GetStdHandle(-10));
        }
        finally { SetStdHandle(-10, original); }
    }

    [DllImport("kernel32.dll", SetLastError = true)] private static extern IntPtr GetStdHandle(int kind);
    [DllImport("kernel32.dll", SetLastError = true)] private static extern bool SetStdHandle(int kind, IntPtr handle);
}
