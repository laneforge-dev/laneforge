using System.Text.Json;
using System.Threading.Channels;
using BenchmarkDotNet.Attributes;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Laneforge.Contracts.Events;
using Laneforge.Contracts.Json;
using Microsoft.Extensions.Options;

namespace Laneforge.Benchmarks.App;

public class ClientEventStreamBenchmarks : BenchmarkBase
{
    private static readonly ReadyEvent Event = new(new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero), false);

    private ClientEventStream _stream = null!;
    private IClientEventSubscription[] _subscriptions = [];
    private Channel<string>[] _legacy = [];

    [Params(0, 1, 3)]
    public int Subscribers { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        _stream = new ClientEventStream(Options.Create(new ClientEventOptions()), TimeProvider.System);
        _subscriptions = [.. Enumerable.Range(0, Subscribers).Select(_ => _stream.Subscribe(null))];
        _legacy = [.. Enumerable.Range(0, Subscribers).Select(_ => Channel.CreateBounded<string>(2048))];
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        foreach (var subscription in _subscriptions)
        {
            subscription.Dispose();
        }
    }

    [Benchmark(Baseline = true)]
    public int LegacySerializeToString()
    {
        var json = JsonSerializer.Serialize(Event, ContractsJsonContext.Default.ReadyEvent);
        var read = 0;
        foreach (var channel in _legacy)
        {
            channel.Writer.TryWrite(json);
            while (channel.Reader.TryRead(out _))
            {
                read++;
            }
        }

        return read;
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
