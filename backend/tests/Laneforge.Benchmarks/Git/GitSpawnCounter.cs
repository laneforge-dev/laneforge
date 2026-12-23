using System.Diagnostics.Metrics;
using Laneforge.Git.Metrics;

namespace Laneforge.Benchmarks.Git;

internal sealed class GitSpawnCounter : IDisposable
{
    private const string CommandDurationName = "laneforge.git.command.duration";

    private readonly MeterListener _listener = new();
    private long _count;

    public GitSpawnCounter()
    {
        _listener.InstrumentPublished = (instrument, listener) =>
        {
            if (instrument.Meter.Name == GitMetrics.MeterName && instrument.Name == CommandDurationName)
            {
                listener.EnableMeasurementEvents(instrument);
            }
        };
        _listener.SetMeasurementEventCallback<double>((_, _, _, _) => Interlocked.Increment(ref _count));
        _listener.Start();
    }

    public long Count => Interlocked.Read(ref _count);

    public void Dispose() => _listener.Dispose();
}
