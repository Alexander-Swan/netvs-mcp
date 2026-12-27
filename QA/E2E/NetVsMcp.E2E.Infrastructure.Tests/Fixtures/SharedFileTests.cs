namespace NetVsMcp.E2E.Infrastructure.Tests.Fixtures;

public sealed class SharedFileTests : IDisposable
{
    private readonly string _path = Path.GetTempFileName();

    public void Dispose() => File.Delete(_path);

    /// <summary>The product keeps a tracepoint file open for writing, exactly like this.</summary>
    [Fact]
    public async Task AFileThatIsBeingWrittenCanBeRead()
    {
        using var stream = new FileStream(_path, FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
        using var writer = new StreamWriter(stream) { AutoFlush = true };

        writer.Write("{\"a\":1}\n{\"a\":2}\n");

        await Assert.ThrowsAsync<IOException>(() => File.ReadAllTextAsync(
            _path,
            TestContext.Current.CancellationToken));

        Assert.Equal("{\"a\":1}\n{\"a\":2}\n", SharedFile.ReadAllText(_path));
        Assert.Equal("{\"a\":1}\n{\"a\":2}\n", await SharedFile.ReadAllTextAsync(_path));
        Assert.Equal(16, SharedFile.ReadAllBytes(_path).Length);
        Assert.Equal(["{\"a\":1}", "{\"a\":2}"], SharedFile.ReadAllLines(_path));
        Assert.Equal(2, RecordFile.Read(_path).Count);
        Assert.Equal(64, FixtureFiles.Hash(_path).Length);
    }

    [Fact]
    public void AReaderDoesNotKeepTheWriterOut()
    {
        using var reader = SharedFile.Open(_path);

        File.AppendAllText(_path, "x");
        File.Delete(_path);
    }

    [Theory]
    [InlineData("")]
    [InlineData("a")]
    [InlineData("a\r\nb\n\nc\n")]
    public void TextReadsAsWithFile(string text)
    {
        File.WriteAllText(_path, text, new UTF8Encoding(true));
        Assert.Equal(File.ReadAllText(_path), SharedFile.ReadAllText(_path));
        Assert.Equal(File.ReadAllLines(_path), SharedFile.ReadAllLines(_path));
        Assert.Equal(File.ReadAllBytes(_path), SharedFile.ReadAllBytes(_path));
        File.WriteAllText(_path, text, Encoding.Unicode);
        Assert.Equal(File.ReadAllText(_path), SharedFile.ReadAllText(_path));
    }

    [Fact]
    public void AMissingRecordFileHasNoRecords() => Assert.Empty(RecordFile.Read(_path + ".missing"));
}
