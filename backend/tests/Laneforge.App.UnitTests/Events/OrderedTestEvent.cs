using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.UnitTests.Events;

internal sealed record OrderedTestEvent(int Value) : IEvent;
