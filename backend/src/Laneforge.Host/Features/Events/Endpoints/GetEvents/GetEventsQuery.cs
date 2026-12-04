using System.Net.ServerSentEvents;

namespace Laneforge.Host.Features.Events.Endpoints.GetEvents;

internal sealed record GetEventsQuery : IStreamQuery<SseItem<string>>;
