using System.Diagnostics.Metrics;
using System.Globalization;
using Laneforge.Contracts.Diagnostics.Models;

namespace Laneforge.Server.Diagnostics;

internal sealed class MetricAccumulator
{
    private readonly Instrument _instrument;
    private readonly Dictionary<string, string> _tags;
    private long _count;
    private double _sum;
    private double _last;

    public MetricAccumulator(Instrument instrument, ReadOnlySpan<KeyValuePair<string, object?>> tags)
    {
        _instrument = instrument;
        _tags = new Dictionary<string, string>(tags.Length, StringComparer.Ordinal);
        foreach (var tag in tags)
        {
            _tags[tag.Key] = Convert.ToString(tag.Value, CultureInfo.InvariantCulture) ?? string.Empty;
        }
    }

    public void Add(double measurement)
    {
        Interlocked.Increment(ref _count);
        Interlocked.Exchange(ref _last, measurement);
        var current = Volatile.Read(ref _sum);
        while (true)
        {
            var seen = Interlocked.CompareExchange(ref _sum, current + measurement, current);
            if (seen.Equals(current))
            {
                return;
            }

            current = seen;
        }
    }

    public MetricValue ToValue() => new(
        _instrument.Meter.Name,
        _instrument.Name,
        _instrument.Unit,
        _tags,
        Interlocked.Read(ref _count),
        Volatile.Read(ref _sum),
        Volatile.Read(ref _last));
}
