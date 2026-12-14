using System.Text.Json;
using AwesomeAssertions.Execution;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Laneforge.Contracts.Events;
using Laneforge.Testing.Events;

namespace Laneforge.Testing.Assertions;

public sealed class EventAssertions(IClientEventStream subject, AssertionChain chain)
{
    public IReadOnlyList<TEvent> HavePublished<TEvent>(Func<TEvent, bool>? predicate = null, string because = "", params object[] becauseArgs)
        where TEvent : IClientEvent
    {
        var matches = new List<TEvent>();
        foreach (var frame in ClientEventRecorder.For(subject).Frames)
        {
            var clientEvent = Deserialize<TEvent>(frame);
            if (clientEvent is not null && (predicate is null || predicate(clientEvent)))
            {
                matches.Add(clientEvent);
            }
        }

        chain.BecauseOf(because, becauseArgs)
            .ForCondition(matches.Count > 0)
            .FailWith("Expected a published {0} matching the predicate{reason}, but none was found.", typeof(TEvent).Name);
        return matches;
    }

    public void NotHavePublished<TEvent>(Func<TEvent, bool>? predicate = null, string because = "", params object[] becauseArgs)
        where TEvent : IClientEvent
    {
        var found = ClientEventRecorder.For(subject).Frames
            .Select(Deserialize<TEvent>)
            .Any(clientEvent => clientEvent is not null && (predicate is null || predicate(clientEvent)));
        chain.BecauseOf(because, becauseArgs)
            .ForCondition(!found)
            .FailWith("Expected no published {0} matching the predicate{reason}, but one was found.", typeof(TEvent).Name);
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
