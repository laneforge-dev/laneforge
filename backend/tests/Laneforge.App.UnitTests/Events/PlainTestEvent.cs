using Laneforge.Contracts.Events;

namespace Laneforge.App.UnitTests.Events;

public sealed record PlainTestEvent(int Value) : IClientEvent
{
    public string Type => "test.plain";
}
