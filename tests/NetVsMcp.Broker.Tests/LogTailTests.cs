using System.Text;
using System.ComponentModel;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using NetVsMcp.Broker.Services;
using Xunit;

namespace NetVsMcp.Broker.Tests;

public sealed class LogTailTests
{
    [Fact]
    public void LogLargerThanClrStringLimitReturnsOnlyRequestedTail()
    {
        WithLog((runtime, path) =>
        {
            using (var file = File.Create(path))
            {
                // Keep a multi-gigabyte boundary fixture cheap and avoid zero-filling
                // the disk while other tests initialize their UI threads.
                if (!DeviceIoControl(file.SafeFileHandle, 0x000900C4, IntPtr.Zero, 0, IntPtr.Zero, 0, out _, IntPtr.Zero))
                    throw new Win32Exception(Marshal.GetLastWin32Error());
                file.SetLength((long)int.MaxValue + 4096);
                file.Seek(-6, SeekOrigin.End);
                file.Write(Encoding.UTF8.GetBytes("abcdef"), 0, 6);
            }
            var result = runtime.Tools.VsGetLogs(1, 3);
            Assert.True(result.Success, result.Message);
            var entry = Assert.Single(result.Value!.Files);
            Assert.Equal("def", entry.Text);
            Assert.True(entry.Truncated);
            Assert.True(entry.Length > int.MaxValue);
        });
    }

    [Theory]
    [InlineData("utf-8")]
    [InlineData("utf-16")]
    [InlineData("utf-16BE")]
    [InlineData("utf-32")]
    public void TailRetainsBomEncodingAndUnicode(string encodingName)
    {
        WithLog((runtime, path) =>
        {
            File.WriteAllText(path, new string('界', 100) + "世界XYZ", Encoding.GetEncoding(encodingName));
            var result = runtime.Tools.VsGetLogs(1, 5);
            Assert.True(result.Success, result.Message);
            var entry = Assert.Single(result.Value!.Files);
            Assert.Equal("世界XYZ", entry.Text);
            Assert.True(entry.Truncated);
        });
    }

    [Fact]
    public void LevelFilterUsesCompleteRecentRecordsAndReportsOmittedWindow()
    {
        WithLog((runtime, path) =>
        {
            using (var file = File.Create(path))
            {
                file.SetLength(5 * 1024 * 1024);
                file.Seek(0, SeekOrigin.End);
                var tail = Encoding.UTF8.GetBytes("\n{\"level\":\"Info\",\"message\":\"ignored\"}\n{\"level\":\"Error\",\"message\":\"recent error\"}\n");
                file.Write(tail, 0, tail.Length);
            }
            var result = runtime.Tools.VsGetLogs(1, 8000, "warning");
            Assert.True(result.Success, result.Message);
            var entry = Assert.Single(result.Value!.Files);
            Assert.Contains("recent error", entry.Text);
            Assert.DoesNotContain("ignored", entry.Text);
            Assert.True(entry.Truncated);
        });
    }

    private static void WithLog(Action<BrokerRuntime, string> check)
    {
        var root = Path.Combine(Path.GetTempPath(), "NetVsMcp.LogTail.Tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var runtime = new BrokerRuntime(BrokerOptions.LocalDefault with { LogsDirectory = root }, new SessionRegistry());
            check(runtime, Path.Combine(root, "tail.log"));
        }
        finally { Directory.Delete(root, recursive: true); }
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeviceIoControl(SafeFileHandle device, uint code, IntPtr input, uint inputSize,
        IntPtr output, uint outputSize, out uint returned, IntPtr overlapped);
}
