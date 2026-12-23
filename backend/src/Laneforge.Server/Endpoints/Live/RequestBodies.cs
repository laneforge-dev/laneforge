using System.IO.Pipelines;
using Laneforge.Common.Abstraction.Memory;

namespace Laneforge.Server.Endpoints.Live;

internal static class RequestBodies
{
    public static async Task<IPooledBuffer<byte>> ReadAsync(PipeReader reader, IBufferPool pool, CancellationToken cancellationToken)
    {
        var body = pool.Rent<byte>(1024);
        try
        {
            while (true)
            {
                var result = await reader.ReadAsync(cancellationToken);
                foreach (var segment in result.Buffer)
                {
                    body.Append(segment.Span);
                }

                reader.AdvanceTo(result.Buffer.End);
                if (result.IsCompleted || result.IsCanceled)
                {
                    return body;
                }
            }
        }
        catch
        {
            body.Dispose();
            throw;
        }
    }
}
