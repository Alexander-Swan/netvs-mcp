namespace NetVsMcp.E2E.Infrastructure.Mcp;

/// <summary>
/// Declares the length of every request. The server does not answer requests in chunks, which the MCP library sends, so
/// without this no test could connect. Remove it with the fix of that defect: then every test covers the fix.
/// </summary>
internal sealed class KnownLengthHandler(HttpMessageHandler inner) : DelegatingHandler(inner)
{
    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        if (request.Content is { } content)
        {
            await content.LoadIntoBufferAsync(cancellationToken);

            // Reading the length of a buffered body also puts it in the headers.
            _ = content.Headers.ContentLength;
        }

        return await base.SendAsync(request, cancellationToken);
    }
}
