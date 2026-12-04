using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Features.Events.Services;

namespace Laneforge.Host.Features.Events.Endpoints.GetEvents;

internal sealed class GetEventsQueryHandler(
    ServerEventBroadcaster broadcaster,
    IHostApplicationLifetime lifetime,
    TimeProvider timeProvider) : IStreamQueryHandler<GetEventsQuery, SseItem<string>>
{
    public async IAsyncEnumerable<SseItem<string>> Handle(
        GetEventsQuery query,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        using var stopping = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, lifetime.ApplicationStopping);
        using var subscription = broadcaster.Subscribe();

        yield return new SseItem<string>(
            JsonSerializer.Serialize(new ReadyEventContract(timeProvider.GetUtcNow()), LaneforgeJsonContext.Default.ReadyEventContract),
            ServerEventTypes.Ready);

        while (await subscription.WaitAsync(stopping.Token))
        {
            while (subscription.TryRead(out var item))
            {
                yield return item;
            }
        }
    }
}
