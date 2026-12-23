using Laneforge.App.Events;
using Laneforge.App.UnitTests.Support;
using Laneforge.Contracts.Events;
using Microsoft.Extensions.Options;

namespace Laneforge.App.UnitTests.Events;

[Collection(MetricsCollection.Name)]
public sealed class ClientEventStreamTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Publish_without_subscribers_skips_serialization_and_later_resume_gets_resync()
    {
        using var skipped = new MeasurementRecorder<long>("app.events.skipped");
        var stream = Stream();
        using (var first = stream.Subscribe(null))
        {
            stream.Publish(Event(1));
            first.TryRead(out var seen).Should().BeTrue();
            first.Dispose();
            stream.Publish(Event(2));
            using var resumed = stream.Subscribe(seen.Id);

            Types(resumed).Should().Equal(ClientEventTypes.Resync);
        }

        skipped.Measurements.Should().NotBeEmpty();
    }

    [Fact]
    public void One_subscriber_receives_events_in_order()
    {
        var stream = Stream();
        using var subscription = stream.Subscribe(null);

        stream.Publish(Event(1));
        stream.Publish(Event(2));
        stream.Publish(Event(3));

        Ids(subscription).Should().Equal($"{stream.Epoch}-1", $"{stream.Epoch}-2", $"{stream.Epoch}-3");
    }

    [Fact]
    public void Overflow_sends_one_resync_and_then_continues()
    {
        var stream = Stream(subscriberCapacity: 64);
        using var subscription = stream.Subscribe(null);
        for (var i = 0; i < 100; i++)
        {
            stream.Publish(Event(i));
        }

        var types = Types(subscription);
        stream.Publish(Event(200));

        types.Should().HaveCount(65);
        types[^1].Should().Be(ClientEventTypes.Resync);
        types.Count(type => type == ClientEventTypes.Resync).Should().Be(1);
        Ids(subscription).Should().Equal($"{stream.Epoch}-101");
    }

    [Fact]
    public void Subscribe_with_last_event_id_replays_the_gap()
    {
        var stream = Stream();
        using var keepAlive = stream.Subscribe(null);
        stream.Publish(Event(1));
        stream.Publish(Event(2));
        stream.Publish(Event(3));

        using var resumed = stream.Subscribe($"{stream.Epoch}-1");

        Ids(resumed).Should().Equal($"{stream.Epoch}-2", $"{stream.Epoch}-3");
    }

    [Fact]
    public void Subscribe_with_unknown_epoch_gets_resync()
    {
        var stream = Stream();
        using var keepAlive = stream.Subscribe(null);
        stream.Publish(Event(1));

        using var resumed = stream.Subscribe("00000000-1");

        Types(resumed).Should().Equal(ClientEventTypes.Resync);
    }

    [Fact]
    public void Subscribe_with_a_future_sequence_gets_resync()
    {
        var stream = Stream();
        using var keepAlive = stream.Subscribe(null);
        stream.Publish(Event(1));

        using var resumed = stream.Subscribe($"{stream.Epoch}-99");

        Types(resumed).Should().Equal(ClientEventTypes.Resync);
    }

    [Fact]
    public void Dispose_removes_the_subscriber()
    {
        var stream = Stream();
        var subscription = stream.Subscribe(null);
        stream.SubscriberCount.Should().Be(1);

        subscription.Dispose();

        stream.SubscriberCount.Should().Be(0);
    }

    [Fact]
    public async Task WaitAsync_returns_heartbeat_after_the_interval()
    {
        var time = new FakeTimeProvider(Now);
        var stream = new ClientEventStream(Options.Create(new ClientEventOptions()), time);
        using var subscription = stream.Subscribe(null);

        var wait = subscription.WaitAsync(TimeSpan.FromSeconds(15), TestContext.Current.CancellationToken).AsTask();
        time.Advance(TimeSpan.FromSeconds(16));

        (await wait.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken)).Should().Be(ClientEventWait.Heartbeat);
    }

    private static ClientEventStream Stream(int subscriberCapacity = 2048) =>
        new(Options.Create(new ClientEventOptions { SubscriberCapacity = subscriberCapacity }), TimeProvider.System);

    private static ReadyEvent Event(int seconds) => new(Now.AddSeconds(seconds), false);

    private static List<string?> Ids(Laneforge.App.Abstraction.Events.IClientEventSubscription subscription)
    {
        var ids = new List<string?>();
        while (subscription.TryRead(out var frame))
        {
            ids.Add(frame.Id);
        }

        return ids;
    }

    private static List<string> Types(Laneforge.App.Abstraction.Events.IClientEventSubscription subscription)
    {
        var types = new List<string>();
        while (subscription.TryRead(out var frame))
        {
            types.Add(frame.Type);
        }

        return types;
    }
}
