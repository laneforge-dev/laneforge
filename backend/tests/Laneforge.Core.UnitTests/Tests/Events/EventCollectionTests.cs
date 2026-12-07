using Laneforge.Core.Events;

namespace Laneforge.Core.UnitTests.Tests.Events;

public sealed class EventCollectionTests
{
    [Fact]
    public void Pop_Should_ReturnEventsInTheOrderTheyWereAdded()
    {
        var events = new EventCollection();

        events.AddEvent(new TestEvent("first"));
        events.AddEvent(new TestEvent("second"));

        events.Pop().Select(collected => collected.Event).Should().Equal(new TestEvent("first"), new TestEvent("second"));
    }

    [Fact]
    public void Pop_Should_ClearTheCollection()
    {
        var events = new EventCollection();
        events.AddEvent(new TestEvent("first"));

        events.Pop();

        events.Pop().Should().BeEmpty();
    }
}
