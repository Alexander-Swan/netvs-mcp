using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace NetVsMcp.Vsix.Capabilities.Shared;

internal sealed class ProcessResult(int exitCode, string standardOutput, string standardError)
{
    public int ExitCode { get; } = exitCode;
    public string StandardOutput { get; } = standardOutput;
    public string StandardError { get; } = standardError;
}

/// <summary>Runs a command-line tool to its end and collects what it wrote.</summary>
internal static class ToolProcess
{
    private static readonly TimeSpan Quiet = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan LongestDrain = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Ends with the process itself. Programs it leaves behind, such as the reusable worker nodes of MSBuild, inherit its
    /// output pipes and keep them open for minutes, so the end of the output is not a condition.
    /// </summary>
    public static ProcessResult Run(ProcessStartInfo start, CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = start };
        var output = new Reader();
        var error = new Reader();

        process.Start();
        process.StandardInput.Close();
        output.Start(process.StandardOutput);
        error.Start(process.StandardError);
        using var registration = cancellationToken.Register(() =>
        {
            try
            {
                if (!process.HasExited) process.Kill();
            }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception)
            {
            }
        });

        process.WaitForExit();

        // What the process wrote itself may still be on its way.
        var drain = Stopwatch.StartNew();
        while (!(output.Ended && error.Ended) && drain.Elapsed < LongestDrain &&
            (drain.Elapsed < Quiet || output.SinceLast < Quiet || error.SinceLast < Quiet))
        {
            Thread.Sleep(10);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new ProcessResult(process.ExitCode, output.Text, error.Text);
    }

    /// <summary>
    /// Reads on a thread of its own. The events of <see cref="Process"/> need the thread pool, and when that is busy they
    /// come too late.
    /// </summary>
    private sealed class Reader
    {
        private readonly StringBuilder text = new();
        private readonly Stopwatch sinceLast = Stopwatch.StartNew();
        private bool ended;

        public void Start(StreamReader source) => new Thread(() => ReadToEnd(source))
        {
            IsBackground = true,
            Name = "NetVsMcp tool output",
        }.Start();

        private void ReadToEnd(StreamReader source)
        {
            try
            {
                while (source.ReadLine() is { } line) Add(line);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
            }

            Add(null);
        }

        private void Add(string? line)
        {
            lock (text)
            {
                sinceLast.Restart();
                if (line is null) ended = true;
                else text.AppendLine(line);
            }
        }

        public bool Ended { get { lock (text) return ended; } }
        public TimeSpan SinceLast { get { lock (text) return sinceLast.Elapsed; } }
        public string Text { get { lock (text) return text.ToString(); } }
    }
}
