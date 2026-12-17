using System.Collections.Concurrent;
using System.Diagnostics.Metrics;
using Laneforge.Contracts.Diagnostics.Models;

namespace Laneforge.Server.Diagnostics;

[SingletonService]
internal sealed class MetricsCollector : IDisposable
{
    private const string MeterPrefix = "Laneforge.";

    private readonly MeterListener _listener = new();
    private readonly ConcurrentDictionary<MetricKey, MetricAccumulator> _values = new();
    private readonly MetricTagText _tagText = new();

    public MetricsCollector()
    {
        _listener.InstrumentPublished = static (instrument, listener) =>
        {
            if (instrument.Meter.Name.StartsWith(MeterPrefix, StringComparison.Ordinal))
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _listener.SetMeasurementEventCallback<long>((instrument, measurement, tags, _) => Record(instrument, measurement, tags));
        _listener.SetMeasurementEventCallback<int>((instrument, measurement, tags, _) => Record(instrument, measurement, tags));
        _listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, _) => Record(instrument, measurement, tags));
        _listener.Start();
    }

    public IReadOnlyList<MetricValue> Snapshot()
    {
        _listener.RecordObservableInstruments();
        return
        [
            .. _values.ToArray()
                .OrderBy(entry => entry.Key.Meter, StringComparer.Ordinal)
                .ThenBy(entry => entry.Key.Name, StringComparer.Ordinal)
                .ThenBy(entry => entry.Key.Tags, StringComparer.Ordinal)
                .Select(entry => entry.Value.ToValue())
        ];
    }

    public void Dispose() => _listener.Dispose();

    private void Record(Instrument instrument, double measurement, ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        var key = new MetricKey(instrument.Meter.Name, instrument.Name, _tagText.For(tags));
        if (!_values.TryGetValue(key, out var accumulator))
        {
            accumulator = _values.GetOrAdd(key, new MetricAccumulator(instrument, tags));
        }

        accumulator.Add(measurement);
    }
}
