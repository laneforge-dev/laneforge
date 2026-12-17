using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace Laneforge.App.UnitTests.Events;

public sealed class EventCollectionTests
{
    [Fact]
    public void Coalescing_event_keeps_its_position_and_the_latest_value()
    {
        var events = new EventCollection();
        var publisher = new RecordingPublisher();

        events.Publish(new CoalescingTestEvent("a", 1));
        events.Publish(new PlainTestEvent(1));
        events.Publish(new CoalescingTestEvent("a", 2));
        events.Publish(new CoalescingTestEvent("b", 3));
        events.PublishTo(publisher);

        publisher.Published.Should().Equal(
            new CoalescingTestEvent("a", 2),
            new PlainTestEvent(1),
            new CoalescingTestEvent("b", 3));
    }

    [Fact]
    public void Non_coalescing_events_are_all_kept()
    {
        var events = new EventCollection();
        var publisher = new RecordingPublisher();

        events.Publish(new PlainTestEvent(1));
        events.Publish(new PlainTestEvent(1));
        events.PublishTo(publisher);

        publisher.Published.Should().HaveCount(2);
        events.ClientEventCount.Should().Be(0);
    }

    [Fact]
    public async Task Handlers_are_dispatched_in_order_after_publish()
    {
        var log = new List<string>();
        var services = new ServiceCollection()
            .AddSingleton(log)
            .AddScoped<IEventHandler<OrderedTestEvent>, OrderedTestEventHandler>()
            .BuildServiceProvider();
        var events = new EventCollection();
        events.Add(new OrderedTestEvent(1));
        events.Add(new OrderedTestEvent(2));
        events.Publish(new PlainTestEvent(1));

        events.PublishTo(new LoggingPublisher(log));
        await events.DispatchAsync(new EventDispatcher(services, NullLogger<EventDispatcher>.Instance), TestContext.Current.CancellationToken);

        log.Should().Equal("published test.plain", "handled 1", "handled 2");
        events.Count.Should().Be(0);
    }
}
