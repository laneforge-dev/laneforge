using Laneforge.Testing.Texts;
using System.Collections.Concurrent;
using Laneforge.Git.Abstraction.Overlaps;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;

namespace Laneforge.Testing.Git;

public sealed class FakeConflictRadar : IConflictRadar
{
    private readonly ConcurrentDictionary<string, IReadOnlyList<RadarChangedFile>> _files = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<RadarLaneQuery> _reads = new();
    private readonly ConcurrentDictionary<string, Exception> _broken = new(StringComparer.Ordinal);
    private Exception? _failNext;

    public IReadOnlyCollection<RadarLaneQuery> Reads => _reads;

    public FakeConflictRadar WithLaneFiles(Guid laneId, params RadarChangedFile[] files)
    {
        _files[laneId.ToString("N")] = files;
        return this;
    }

    public FakeConflictRadar FailNextRead(Exception exception)
    {
        _failNext = exception;
        return this;
    }

    public FakeConflictRadar FailLane(Guid laneId, Exception exception)
    {
        _broken[laneId.ToString("N")] = exception;
        return this;
    }

    public FakeConflictRadar RestoreLane(Guid laneId)
    {
        _broken.TryRemove(laneId.ToString("N"), out _);
        return this;
    }

    public Task<RadarLaneChanges> ReadLaneAsync(RadarLaneQuery query, CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _failNext, null) is { } failure)
        {
            return Task.FromException<RadarLaneChanges>(failure);
        }

        if (_broken.TryGetValue(query.Key, out var broken))
        {
            return Task.FromException<RadarLaneChanges>(broken);
        }

        _reads.Enqueue(query);
        var files = _files.GetValueOrDefault(query.Key) ?? [];
        var uncommitted = files.Any(static file => file.Uncommitted);
        return Task.FromResult(new RadarLaneChanges(
            query.Key,
            query.DisplayName,
            query.HeadCommit,
            query.BaseCommit,
            new GitDivergence(0, files.Any(static file => file.Committed) ? 1 : 0),
            uncommitted,
            files,
            new Dictionary<string, GitFileDiff>(StringComparer.Ordinal)));
    }

    public IReadOnlyList<RadarOverlap> FindOverlaps(IReadOnlyList<RadarLaneChanges> lanes)
    {
        var byPath = new SortedDictionary<string, List<RadarOverlapLane>>(StringComparer.Ordinal);
        foreach (var lane in lanes)
        {
            foreach (var file in lane.Files)
            {
                if (!byPath.TryGetValue(file.Path, out var entries))
                {
                    entries = [];
                    byPath[file.Path] = entries;
                }

                entries.Add(new RadarOverlapLane(lane.Key, file.Kind, file.Committed, file.Uncommitted));
            }
        }

        var overlaps = new List<RadarOverlap>();
        foreach (var (path, entries) in byPath)
        {
            if (entries.Count > 1)
            {
                overlaps.Add(new RadarOverlap(path, entries, RadarOverlapRisk.High, TestText.Of($"{entries.Count} lanes change {path}")));
            }
        }

        return overlaps;
    }
}
