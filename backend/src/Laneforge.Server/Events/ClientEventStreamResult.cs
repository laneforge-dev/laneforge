using System.Text.Json;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;
using Microsoft.AspNetCore.Http.Features;

namespace Laneforge.Server.Events;

internal sealed class ClientEventStreamResult(
    IClientEventStream stream,
    string? lastEventId,
    ClientEventStreamOptions options,
    TimeProvider time) : IResult
{
    public async Task ExecuteAsync(HttpContext httpContext)
    {
        var response = httpContext.Response;
        response.ContentType = "text/event-stream";
        response.Headers.CacheControl = "no-cache";
        httpContext.Features.GetRequiredFeature<IHttpResponseBodyFeature>().DisableBuffering();
        var stopping = httpContext.RequestServices.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(httpContext.RequestAborted, stopping);
        using var subscription = stream.Subscribe(lastEventId);
        var writer = response.BodyWriter;
        try
        {
            SseFrameWriter.Write(writer, ReadyFrame(lastEventId is not null));
            await writer.FlushAsync(linked.Token);
            var followUpDue = true;
            while (true)
            {
                var wait = await subscription.WaitAsync(followUpDue ? options.FollowUpDelay : options.Heartbeat, linked.Token);
                if (wait == ClientEventWait.Closed)
                {
                    return;
                }

                if (wait == ClientEventWait.Heartbeat)
                {
                    SseFrameWriter.WriteHeartbeat(writer);
                }

                followUpDue = wait == ClientEventWait.Items;

                while (subscription.TryRead(out var frame))
                {
                    SseFrameWriter.Write(writer, frame);
                }

                await writer.FlushAsync(linked.Token);
            }
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested)
        {
        }
    }

    private ClientEventFrame ReadyFrame(bool resumed)
    {
        var ready = new ReadyEvent(time.GetUtcNow(), resumed);
        var data = JsonSerializer.SerializeToUtf8Bytes(ready, ContractsJsonContext.Default.ReadyEvent);
        return new ClientEventFrame(null, ready.Type, data);
    }
}
