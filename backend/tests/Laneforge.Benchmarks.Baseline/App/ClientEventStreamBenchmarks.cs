using System.Text.Json;
using BenchmarkDotNet.Attributes;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Host.Common.Infrastructure.Json;
using Laneforge.Host.Features.Events.Services;

namespace Laneforge.Benchmarks.Baseline.App;

[Scenario("event handler JsonSerializer.Serialize to string + ServerEventBroadcaster.Publish + subscription drain")]
public class ClientEventStreamBenchmarks : BenchmarkBase
{
    private static readonly ReadyEventContract Event = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));

    private ServerEventBroadcaster _broadcaster = null!;
    private ServerEventSubscription[] _subscriptions = [];

    [Params(0, 1, 3)]
    public int Subscribers { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _broadcaster = new ServerEventBroadcaster();
        _subscriptions = [.. Enumerable.Range(0, Subscribers).Select(_ => _broadcaster.Subscribe())];
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }
    }

    [Benchmark]
    public int Publish()
    {
        PublishOne();
        return Drain();
    }

    [Benchmark(OperationsPerInvoke = 64)]
    public int Burst64()
    {
        for (var i = 0; i < 64; i++)
        {
            PublishOne();
        }

        return Drain();
    }

    private void PublishOne() =>
        _broadcaster.Publish(ServerEventTypes.Ready, JsonSerializer.Serialize(Event, LaneforgeJsonContext.Default.ReadyEventContract));

    private int Drain()
    {
        var read = 0;
        foreach (var subscription in _subscriptions)
        {
            while (subscription.TryRead(out _))
            {
                read++;
            }
        }

        return read;
    }
}
