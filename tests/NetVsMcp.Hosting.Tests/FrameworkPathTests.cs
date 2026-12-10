using NetVsMcp.Broker.Services;

namespace NetVsMcp.Hosting.Tests;

public sealed class FrameworkPathTests
{
    [Theory]
    [InlineData(@"C:\Code", @"C:\Code\literal%20name#1.cs", @"literal%20name#1.cs")]
    [InlineData(@"C:\Code\App", @"C:\Code\Other\my file.cs", @"..\Other\my file.cs")]
    [InlineData(@"C:\Code", @"D:\Other\file.cs", @"D:\Other\file.cs")]
    public void RelativePathsPreserveLiteralFileNames(string root, string path, string expected) =>
        Assert.Equal(expected, PortablePath.GetRelativePath(root, path));

    [Theory]
    [InlineData(@"C:\", "\"C:\\\\\"")]
    [InlineData(@"C:\my code", "\"C:\\my code\"")]
    public void ProcessArgumentsPreserveTrailingSeparators(string argument, string expected) =>
        Assert.Equal(expected, ProcessArguments.Quote(argument));
}
