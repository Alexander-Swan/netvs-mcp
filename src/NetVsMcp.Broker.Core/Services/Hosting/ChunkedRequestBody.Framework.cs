#if NET472
using System.Globalization;
using System.IO;
using System.Text;
using EmbedIO;

namespace NetVsMcp.Broker.Services;

/// <summary>
/// Reads a request body sent without a Content-Length. EmbedIO reports such a body as empty and then takes its chunks
/// for the next request on the connection.
/// </summary>
internal sealed class ChunkedRequestBody
{
    private const int MaxLineLength = 8192;
    private const int MaxTrailers = 100;
    private readonly IHttpRequest request;
    private readonly Stream source;
    private readonly byte[] single = new byte[1];
    private long remaining;
    private bool started;
    private bool malformed;

    private ChunkedRequestBody(IHttpRequest request)
    {
        this.request = request;
        // EmbedIO only hands out the connection's bytes for a declared length. This one is never reached, because
        // reading stops at the last chunk.
        request.Headers["Content-Length"] = long.MaxValue.ToString(CultureInfo.InvariantCulture);
        source = request.InputStream;
    }

    /// <summary>The whole body was read, so the connection can take another request.</summary>
    public bool IsComplete { get; private set; }

    public static bool IsChunked(IHttpRequest request) =>
        string.Equals(request.Headers["Transfer-Encoding"]?.Trim(), "chunked", StringComparison.OrdinalIgnoreCase);

    public static ChunkedRequestBody Open(IHttpRequest request) => new(request);

    /// <summary>Returns 0 after the last chunk. Throws <see cref="InvalidDataException"/> for a malformed body.</summary>
    public async Task<int> ReadAsync(byte[] buffer, CancellationToken token)
    {
        try { return await ReadChunkAsync(buffer, token).ConfigureAwait(false); }
        catch (InvalidDataException) { malformed = true; throw; }
    }

    private async Task<int> ReadChunkAsync(byte[] buffer, CancellationToken token)
    {
        if (IsComplete) return 0;
        if (remaining == 0)
        {
            if (started && (await ReadLineAsync(token).ConfigureAwait(false)).Length != 0)
                throw new InvalidDataException("A chunk is longer than its declared size.");
            started = true;
            remaining = ParseSize(await ReadLineAsync(token).ConfigureAwait(false));
            if (remaining == 0)
            {
                await SkipTrailersAsync(token).ConfigureAwait(false);
                IsComplete = true;
                // Otherwise EmbedIO waits for the rest of the declared length before it takes the next request.
                request.Headers.Remove("Content-Length");
                return 0;
            }
        }
        var count = await source.ReadAsync(buffer, 0, (int)Math.Min(buffer.Length, remaining), token).ConfigureAwait(false);
        if (count == 0) throw new InvalidDataException("The connection ended inside a chunk.");
        remaining -= count;
        return count;
    }

    /// <summary>
    /// Reads what a refused request left, so that the client gets the answer and can go on. Returns false when the
    /// connection cannot be used again: the body is malformed, longer than the limit, or does not arrive in time.
    /// </summary>
    public async Task<bool> TryDrainAsync(long limit, TimeSpan timeout, CancellationToken token)
    {
        if (malformed) return false;
        // A socket read on .NET Framework cannot be cancelled. One that is late ends when the connection is closed.
        var drain = ReadRestAsync(limit, token);
        return await Task.WhenAny(drain, Task.Delay(timeout, token)).ConfigureAwait(false) == drain &&
            await drain.ConfigureAwait(false);
    }

    private async Task<bool> ReadRestAsync(long limit, CancellationToken token)
    {
        try
        {
            var buffer = new byte[8192];
            for (long total = 0; !IsComplete && total <= limit;) total += await ReadAsync(buffer, token).ConfigureAwait(false);
            return IsComplete;
        }
        catch (Exception ex) when (ex is InvalidDataException or IOException or ObjectDisposedException or OperationCanceledException)
        { return false; }
    }

    private static long ParseSize(string line)
    {
        var end = line.IndexOf(';');
        var digits = (end < 0 ? line : line.Substring(0, end)).Trim();
        return long.TryParse(digits, NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var size) && size >= 0
            ? size
            : throw new InvalidDataException("A chunk size is not a valid number.");
    }

    private async Task SkipTrailersAsync(CancellationToken token)
    {
        for (var count = 0; (await ReadLineAsync(token).ConfigureAwait(false)).Length != 0; count++)
            if (count == MaxTrailers) throw new InvalidDataException("The request has too many trailers.");
    }

    // One byte at a time: bytes read past the line could not be given back to the connection.
    private async Task<string> ReadLineAsync(CancellationToken token)
    {
        var line = new StringBuilder();
        while (await source.ReadAsync(single, 0, 1, token).ConfigureAwait(false) == 1)
        {
            if (single[0] == '\n')
            {
                if (line.Length > 0 && line[line.Length - 1] == '\r') line.Length--;
                return line.ToString();
            }
            if (line.Length == MaxLineLength) throw new InvalidDataException("A chunk header is too long.");
            line.Append((char)single[0]);
        }
        throw new InvalidDataException("The connection ended inside a chunk header.");
    }
}
#endif
