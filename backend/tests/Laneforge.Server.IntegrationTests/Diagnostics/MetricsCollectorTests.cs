using System.Diagnostics.Metrics;
using Laneforge.Contracts.Diagnostics.Models;
using Laneforge.Server.Diagnostics;

namespace Laneforge.Server.IntegrationTests.Diagnostics;

public sealed class MetricsCollectorTests : IDisposable
{
    private readonly Meter _meter = new("Laneforge.Tests." + Guid.NewGuid().ToString("N"));
    private readonly MetricsCollector _collector = new();

    [Fact]
    public void Measurements_are_grouped_by_tag_set()
    {
        var counter = _meter.CreateCounter<long>("calls");
        counter.Add(2, new KeyValuePair<string, object?>("outcome", "ok"));
        counter.Add(3, new KeyValuePair<string, object?>("outcome", "ok"));
        counter.Add(1, new KeyValuePair<string, object?>("outcome", "failed"));

        var values = Own();

        values.Should().HaveCount(2);
        values.Single(value => value.Tags["outcome"] == "ok").Should().Match<MetricValue>(value => value.Count == 2 && value.Sum == 5 && value.Last == 3);
    }

    [Fact]
    public void Observable_instruments_are_read_with_the_snapshot()
    {
        _meter.CreateObservableGauge("size", () => 42);

        Own().Should().ContainSingle().Which.Last.Should().Be(42);
    }

    [Fact]
    public void Concurrent_measurements_are_all_counted()
    {
        var histogram = _meter.CreateHistogram<double>("time", "ms");

        Parallel.For(0, 10_000, _ => histogram.Record(1));

        Own().Should().ContainSingle().Which.Should().Match<MetricValue>(value => value.Count == 10_000 && value.Sum == 10_000);
    }

    public void Dispose()
    {
        _collector.Dispose();
        _meter.Dispose();
    }

    private MetricValue[] Own() => [.. _collector.Snapshot().Where(value => value.Meter == _meter.Name)];
}
