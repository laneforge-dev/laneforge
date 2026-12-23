using BenchmarkDotNet.Attributes;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Laneforge.Contracts.Events;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.App;

[Scenario("Client event stream", "ClientEventStream.Publish + subscriber drain", 93, "69/93-f5-app-server-foundation", "one `ready` client event published and drained by every subscriber; `Burst64` publishes 64 events per drain and reports the time per event")]
public class ClientEventStreamBenchmarks : BenchmarkBase
{
    private static readonly ReadyEvent Event = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), false);

    private ClientEventStream _stream = null!;
    private IClientEventSubscription[] _subscriptions = [];

    [Params(0, 1, 3)]
    public int Subscribers { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _stream = new ClientEventStream(Options.Create(new ClientEventOptions()), TimeProvider.System);
        _subscriptions = [.. Enumerable.Range(0, Subscribers).Select(_ => _stream.Subscribe(null))];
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
        _stream.Publish(Event);
        return Drain();
    }

    [Benchmark(OperationsPerInvoke = 64)]
    public int Burst64()
    {
        for (var i = 0; i < 64; i++)
        {
            _stream.Publish(Event);
        }

        return Drain();
    }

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
