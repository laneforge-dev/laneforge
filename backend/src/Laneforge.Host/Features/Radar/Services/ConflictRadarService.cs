using System.Collections.Concurrent;
using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Core.Radar;
using Laneforge.Host.Features.Events.Services;
using Laneforge.Host.Features.Radar.Extensions;
using Laneforge.Host.Features.Radar.Models;

namespace Laneforge.Host.Features.Radar.Services;

[SingletonService]
internal sealed partial class ConflictRadarService(
    ConflictRadarAnalyzer analyzer,
    ILaneforgeDatabase database,
    ServerEventBroadcaster broadcaster,
    RadarWorktreeWatcher watcher,
    ILogger<ConflictRadarService> logger)
{
    private readonly ConcurrentDictionary<Guid, RadarCacheEntry> _entries = new();

    public async Task<RadarSnapshotContract> GetSnapshotAsync(RadarRepository repository, CancellationToken cancellationToken) =>
        _entries.TryGetValue(repository.Id, out var entry) && entry.LatestSnapshot is { } snapshot
            ? snapshot
            : await RefreshAsync(repository, cancellationToken);

    public async Task<RadarSnapshotContract> RefreshAsync(RadarRepository repository, CancellationToken cancellationToken)
    {
        var entry = _entries.GetOrAdd(repository.Id, _ => new RadarCacheEntry());
        await entry.AnalysisLock.WaitAsync(cancellationToken);
        try
        {
            var storedLanes = await database.Lanes.ForRepository(repository.Id).ToListAsync(cancellationToken);
            var snapshot = (await analyzer.AnalyzeAsync(repository, cancellationToken)).ToContract();
            var heads = snapshot.Lanes.Where(lane => lane.Branch is not null)
                .ToDictionary(lane => lane.Branch!, lane => lane.HeadCommit, StringComparer.Ordinal);
            foreach (var lane in storedLanes)
            {
                if (heads.TryGetValue(lane.Branch, out var head) && lane.LastHeadCommit != head)
                {
                    await database.RecordHeadAsync(lane, head, cancellationToken);
                }
            }
            var fingerprint = JsonSerializer.Serialize(
                snapshot with { AnalyzedAt = default },
                LaneforgeJsonContext.Default.RadarSnapshotContract);

            if (entry.LatestSnapshot is not null && fingerprint == entry.LatestFingerprint)
            {
                return entry.LatestSnapshot;
            }

            entry.LatestSnapshot = snapshot;
            entry.LatestFingerprint = fingerprint;

            watcher.Watch(repository.Id, WatchedPaths(repository, snapshot));

            LogRadarChanged(repository.Path, snapshot.Lanes.Count, snapshot.Overlaps.Count);
            broadcaster.Publish(
                ServerEventTypes.RadarUpdated,
                JsonSerializer.Serialize(snapshot, LaneforgeJsonContext.Default.RadarSnapshotContract));

            return snapshot;
        }
        finally
        {
            entry.AnalysisLock.Release();
        }
    }

    public RadarSnapshotContract? FindCachedSnapshot(Guid repositoryId) =>
        _entries.TryGetValue(repositoryId, out var entry) ? entry.LatestSnapshot : null;

    public void Forget(Guid repositoryId)
    {
        _entries.TryRemove(repositoryId, out _);
        watcher.Unwatch(repositoryId);
    }

    private static string[] WatchedPaths(RadarRepository repository, RadarSnapshotContract snapshot) =>
    [
        .. snapshot.Lanes
            .Select(lane => lane.WorktreePath)
            .OfType<string>()
            .Prepend(repository.Path)
            .Distinct(StringComparer.Ordinal)
    ];

    [LoggerMessage(Level = LogLevel.Information, Message = "Radar of {RepositoryPath} changed: {LaneCount} lanes, {OverlapCount} overlaps")]
    private partial void LogRadarChanged(string repositoryPath, int laneCount, int overlapCount);
}
