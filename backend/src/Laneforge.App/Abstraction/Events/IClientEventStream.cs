namespace Laneforge.App.Abstraction.Events;

public interface IClientEventStream
{
    int SubscriberCount { get; }

    IClientEventSubscription Subscribe(string? lastEventId);
}
