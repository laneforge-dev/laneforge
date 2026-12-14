using Laneforge.Contracts.Events;

namespace Laneforge.App.UnitTests.Events;

public sealed record CoalescingTestEvent(string Key, int Value) : ICoalescingClientEvent
{
    public string Type => "test.coalescing";

    public string CoalescingKey => Key;
}
