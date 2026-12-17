using System.Diagnostics.Metrics;
using Laneforge.App.Metrics;

namespace Laneforge.App.UnitTests.Support;

public sealed class MeasurementRecorder<T> : IDisposable
    where T : struct
{
    private readonly MeterListener _listener = new();
    private readonly List<RecordedMeasurement<T>> _measurements = [];

    public MeasurementRecorder(string instrument)
    {
        _listener.InstrumentPublished = (published, listener) =>
        {
            if (published.Meter.Name == AppMetrics.MeterName && published.Name == instrument)
            {
                listener.EnableMeasurementEvents(published);
            }
        };
        _listener.SetMeasurementEventCallback<T>((_, value, tags, _) =>
        {
            lock (_measurements)
            {
                _measurements.Add(new RecordedMeasurement<T>(value, tags.ToArray()));
            }
        });
        _listener.Start();
    }

    public IReadOnlyList<RecordedMeasurement<T>> Measurements
    {
        get
        {
            lock (_measurements)
            {
                return [.. _measurements];
            }
        }
    }

    public void Dispose() => _listener.Dispose();
}
