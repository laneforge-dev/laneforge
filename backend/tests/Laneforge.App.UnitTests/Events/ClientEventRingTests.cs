using System.Text;
using Laneforge.App.Events;
using Microsoft.Extensions.Options;

namespace Laneforge.App.UnitTests.Events;

public sealed class ClientEventRingTests
{
    [Fact]
    public void Add_wraps_at_capacity_and_keeps_the_newest_frames()
    {
        var ring = new ClientEventRing(3);
        for (var sequence = 1; sequence <= 5; sequence++)
        {
            ring.Add(sequence, Frame(sequence));
        }

        var subscription = Subscription();
        ring.TryReplayAfter(2, subscription).Should().BeTrue();

        ring.Count.Should().Be(3);
        Ids(subscription).Should().Equal("e-3", "e-4", "e-5");
    }

    [Fact]
    public void TryReplayAfter_inside_the_window_offers_only_newer_frames()
    {
        var ring = new ClientEventRing(8);
        for (var sequence = 1; sequence <= 4; sequence++)
        {
            ring.Add(sequence, Frame(sequence));
        }

        var subscription = Subscription();

        ring.TryReplayAfter(2, subscription).Should().BeTrue();
        Ids(subscription).Should().Equal("e-3", "e-4");
    }

    [Fact]
    public void TryReplayAfter_before_the_window_fails()
    {
        var ring = new ClientEventRing(2);
        for (var sequence = 1; sequence <= 5; sequence++)
        {
            ring.Add(sequence, Frame(sequence));
        }

        ring.TryReplayAfter(1, Subscription()).Should().BeFalse();
    }

    [Fact]
    public void Reset_drops_frames_and_rejects_older_sequences()
    {
        var ring = new ClientEventRing(4);
        ring.Add(1, Frame(1));
        ring.Add(2, Frame(2));

        ring.Reset(10);

        ring.Count.Should().Be(0);
        ring.TryReplayAfter(2, Subscription()).Should().BeFalse();
        ring.TryReplayAfter(9, Subscription()).Should().BeTrue();
    }

    private static ClientEventFrame Frame(long sequence) =>
        new($"e-{sequence}", "test", Encoding.UTF8.GetBytes("{}"));

    private static ClientEventSubscription Subscription() =>
        new(new ClientEventStream(Options.Create(new ClientEventOptions()), TimeProvider.System), 64, TimeProvider.System);

    private static List<string?> Ids(ClientEventSubscription subscription)
    {
        var ids = new List<string?>();
        while (subscription.TryRead(out var frame))
        {
            ids.Add(frame.Id);
        }

        return ids;
    }
}
