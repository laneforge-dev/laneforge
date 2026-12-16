using System.Diagnostics.Metrics;
using Laneforge.App.Persistence.Operations;

namespace Laneforge.App.Metrics;

internal static class AppMetrics
{
    public const string MeterName = "Laneforge.App";
    public static readonly Meter Meter = new(MeterName);

    public static readonly Histogram<double> HandlerDuration = Meter.CreateHistogram<double>("app.handler.duration", "ms");
    public static readonly Counter<long> StoreCommits = Meter.CreateCounter<long>("app.store.commits");
    public static readonly Counter<long> OperationRecoveries = Meter.CreateCounter<long>("app.operations.recoveries");
    public static readonly Counter<long> EventHandlerFailures = Meter.CreateCounter<long>("app.events.handler_failures");
    public static readonly Counter<long> ClientEventsPublished = Meter.CreateCounter<long>("app.events.published");
    public static readonly Counter<long> ClientEventsSkipped = Meter.CreateCounter<long>("app.events.skipped");
    public static readonly Counter<long> ClientEventResyncs = Meter.CreateCounter<long>("app.events.resyncs");
    public static readonly UpDownCounter<int> ClientEventSubscribers = Meter.CreateUpDownCounter<int>("app.events.clients");
    public static readonly Histogram<int> RunLoopBatchSize = Meter.CreateHistogram<int>("app.run_loop.batch_size");

    public static readonly Histogram<double> RadarRefreshDuration = Meter.CreateHistogram<double>("app.radar.refresh.duration", "ms");
    public static readonly Counter<long> RadarWatcherEvents = Meter.CreateCounter<long>("app.radar.watcher.events");
    public static readonly Counter<long> ObservedChunks = Meter.CreateCounter<long>("app.observed.chunks");

    private static readonly KeyValuePair<string, object?> WithGit = new("git", true);
    private static readonly KeyValuePair<string, object?> WithoutGit = new("git", false);
    private static readonly KeyValuePair<string, object?> Preparing = new("state", "preparing");
    private static readonly KeyValuePair<string, object?> Committed = new("state", "committed");
    private static readonly KeyValuePair<string, object?> Succeeded = new("outcome", "ok");
    private static readonly KeyValuePair<string, object?> Failed = new("outcome", "failed");
    private static readonly KeyValuePair<string, object?> Kept = new("outcome", "kept");
    private static readonly KeyValuePair<string, object?> Ignored = new("outcome", "ignored");

    public static void RecordWatcherEvent(bool kept) => RadarWatcherEvents.Add(1, kept ? Kept : Ignored);

    public static void RecordCommit(bool withGit) => StoreCommits.Add(1, withGit ? WithGit : WithoutGit);

    public static void RecordRecovery(OperationState state, bool succeeded) =>
        OperationRecoveries.Add(1, state == OperationState.Committed ? Committed : Preparing, succeeded ? Succeeded : Failed);
}
