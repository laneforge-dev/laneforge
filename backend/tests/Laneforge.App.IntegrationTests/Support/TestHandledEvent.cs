using Laneforge.App.Abstraction.Events;

namespace Laneforge.App.IntegrationTests.Support;

internal sealed record TestHandledEvent(int Value) : IEvent;
