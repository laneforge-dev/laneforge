using AwesomeAssertions.Execution;
using Laneforge.App.Abstraction.Events;

namespace Laneforge.Testing.Assertions;

public static class EventAssertionExtensions
{
    public static EventAssertions Should(this IClientEventStream stream) =>
        new(stream, AssertionChain.GetOrCreate());
}
