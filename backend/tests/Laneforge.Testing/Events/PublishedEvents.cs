using System.Text.Json;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Laneforge.Contracts.Events;

namespace Laneforge.Testing.Events;

public static class PublishedEvents
{
    public static IReadOnlyList<TEvent> Published<TEvent>(this IClientEventStream stream)
        where TEvent : IClientEvent
    {
        var events = new List<TEvent>();
        foreach (var frame in ClientEventRecorder.For(stream).Frames)
        {
            if (Deserialize<TEvent>(frame) is { } clientEvent)
            {
                events.Add(clientEvent);
            }
        }

        return events;
    }

    private static TEvent? Deserialize<TEvent>(ClientEventFrame frame)
        where TEvent : IClientEvent
    {
        try
        {
            var clientEvent = JsonSerializer.Deserialize(frame.Data.Span, ClientEventTypeInfo<TEvent>.Value);
            return clientEvent is not null && clientEvent.Type == frame.Type ? clientEvent : default;
        }
        catch (JsonException)
        {
            return default;
        }
    }
}
