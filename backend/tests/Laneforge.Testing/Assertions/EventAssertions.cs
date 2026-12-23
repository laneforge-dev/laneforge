using AwesomeAssertions.Execution;
using Laneforge.App.Abstraction.Events;
using Laneforge.Contracts.Events;
using Laneforge.Testing.Events;

namespace Laneforge.Testing.Assertions;

public sealed class EventAssertions(IClientEventStream subject, AssertionChain chain)
{
    public IReadOnlyList<TEvent> HavePublished<TEvent>(Func<TEvent, bool>? predicate = null, string because = "", params object[] becauseArgs)
        where TEvent : IClientEvent
    {
        var matches = subject.Published<TEvent>().Where(clientEvent => predicate is null || predicate(clientEvent)).ToList();
        chain.BecauseOf(because, becauseArgs)
            .ForCondition(matches.Count > 0)
            .FailWith("Expected a published {0} matching the predicate{reason}, but none was found.", typeof(TEvent).Name);
        return matches;
    }

    public void NotHavePublished<TEvent>(Func<TEvent, bool>? predicate = null, string because = "", params object[] becauseArgs)
        where TEvent : IClientEvent
    {
        var found = subject.Published<TEvent>().Any(clientEvent => predicate is null || predicate(clientEvent));
        chain.BecauseOf(because, becauseArgs)
            .ForCondition(!found)
            .FailWith("Expected no published {0} matching the predicate{reason}, but one was found.", typeof(TEvent).Name);
    }
}
