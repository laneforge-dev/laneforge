using System.Net;

namespace Laneforge.Server.IntegrationTests.Attachments;

internal sealed class UnsentContent : HttpContent
{
    private int _started;

    public UnsentContent(long length)
    {
        Headers.ContentLength = length;
    }

    public bool Started => Volatile.Read(ref _started) == 1;

    protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
    {
        Interlocked.Exchange(ref _started, 1);
        throw new InvalidOperationException("The body must not be requested.");
    }

    protected override bool TryComputeLength(out long length)
    {
        length = Headers.ContentLength ?? 0;
        return Headers.ContentLength is not null;
    }
}
