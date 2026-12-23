using Laneforge.Contracts.Events;

namespace Laneforge.App.Abstraction.Events;

internal interface IClientEventPublication
{
    bool Replaces(ICoalescingClientEvent candidate);

    void PublishTo(IClientEventPublisher publisher);
}
