using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Core.Radar;
using Laneforge.Host.Features.Radar.Events;
using Laneforge.Host.Features.Radar.Extensions;
using Laneforge.Host.Features.Radar.Models;

namespace Laneforge.Host.Features.Radar.Services;

[ScopedService]
internal sealed partial class ConflictRadarService(
    RadarSnapshotCache cache,
    ConflictRadarAnalyzer analyzer,
    ILaneforgeDatabase database,
    IEventCollection events,
    RadarWorktreeWatcher watcher,
    ILogger<ConflictRadarService> logger)
{
    public async Task<RadarSnapshotContract> GetSnapshotAsync(RadarRepository repository, CancellationToken cancellationToken) =>
        cache.Entries.TryGetValue(repository.Id, out var entry) && entry.LatestSnapshot is { } snapshot
            ? snapshot
            : await RefreshAsync(repository, cancellationToken);

    public async Task<RadarSnapshotContract> RefreshAsync(RadarRepository repository, CancellationToken cancellationToken)
    {
        var entry = cache.Entries.GetOrAdd(repository.Id, _ => new RadarCacheEntry());
        await entry.AnalysisLock.WaitAsync(cancellationToken);
        try
        {
            var storedLanes = await database.Lanes.ForRepository(repository.Id).ToListAsync(cancellationToken);
            var snapshot = (await analyzer.AnalyzeAsync(repository, cancellationToken)).ToContract();
            var storedByBranch = storedLanes.ToDictionary(lane => lane.Branch, StringComparer.Ordinal);
            snapshot = snapshot with
            {
                Lanes =
                [
                    .. snapshot.Lanes.Select(lane =>
                        lane.Branch is { } branch && storedByBranch.TryGetValue(branch, out var stored)
                            ? lane with { ArchivedAt = stored.ArchivedAt }
                            : lane)
                ]
            };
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
            events.AddEvent(new RadarUpdated(snapshot));
            await database.SaveChangesAsync(cancellationToken);

            return snapshot;
        }
        finally
        {
            entry.AnalysisLock.Release();
        }
    }

    public RadarSnapshotContract? FindCachedSnapshot(Guid repositoryId) =>
        cache.Entries.TryGetValue(repositoryId, out var entry) ? entry.LatestSnapshot : null;

    public void Forget(Guid repositoryId)
    {
        cache.Entries.TryRemove(repositoryId, out _);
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
