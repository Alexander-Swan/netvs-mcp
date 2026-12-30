using System.Diagnostics;
using System.IO;
using System.Runtime.CompilerServices;
using System.Runtime.Serialization;
using System.Text;

namespace System;

/// <summary>Methods of newer .NET versions that the tests use and .NET Framework does not have.</summary>
internal static class FrameworkPolyfills
{
    private static readonly ThreadLocal<Random> RandomOfThread = new(() => new Random(Guid.NewGuid().GetHashCode()));

    extension(Environment)
    {
        public static int ProcessId
        {
            get
            {
                using var process = Process.GetCurrentProcess();
                return process.Id;
            }
        }
    }

    extension(Random)
    {
        public static Random Shared => RandomOfThread.Value!;
    }

    extension(DateTimeOffset)
    {
        public static DateTimeOffset UnixEpoch => DateTimeOffset.FromUnixTimeSeconds(0);
    }

    extension(File)
    {
        public static async Task WriteAllTextAsync(string path, string contents)
        {
            using var writer = new StreamWriter(path, append: false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            await writer.WriteAsync(contents);
        }
    }

    extension(Directory)
    {
        public static DirectoryInfo CreateTempSubdirectory(string prefix) =>
            Directory.CreateDirectory(Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N")));
    }

    extension(Path)
    {
        public static string GetRelativePath(string relativeTo, string path)
        {
            var root = new Uri(Path.GetFullPath(relativeTo).TrimEnd('\\', '/') + "\\");
            var relative = root.MakeRelativeUri(new Uri(Path.GetFullPath(path)));
            return Uri.UnescapeDataString(relative.ToString()).Replace('/', '\\');
        }
    }

    extension(RuntimeHelpers)
    {
        public static object GetUninitializedObject(Type type) => FormatterServices.GetUninitializedObject(type);
    }

    public static async Task WaitAsync(this Task task, TimeSpan timeout)
    {
        using var stopWaiting = new CancellationTokenSource();
        if (await Task.WhenAny(task, Task.Delay(timeout, stopWaiting.Token)) != task) throw new TimeoutException();
        stopWaiting.Cancel();
        await task;
    }

    public static async Task<T> WaitAsync<T>(this Task<T> task, TimeSpan timeout)
    {
        await ((Task)task).WaitAsync(timeout);
        return await task;
    }
}
