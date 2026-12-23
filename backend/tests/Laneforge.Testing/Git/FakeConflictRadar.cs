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
    private readonly ConcurrentDictionary<string, (GitOperationKind Operation, int Conflicts)> _operations = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, int> _behind = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, IReadOnlyList<string>> _baseConflicts = new(StringComparer.Ordinal);
    private readonly ConcurrentQueue<(string BaseCommit, string HeadCommit)> _baseConflictReads = new();
    private Exception? _failNext;

    public Func<RadarLaneQuery, CancellationToken, Task>? Reading { get; set; }

    public IReadOnlyCollection<RadarLaneQuery> Reads => _reads;

    public IReadOnlyCollection<(string BaseCommit, string HeadCommit)> BaseConflictReads => _baseConflictReads;

    public FakeConflictRadar WithLaneBehind(Guid laneId, int behind)
    {
        _behind[laneId.ToString("N")] = behind;
        return this;
    }

    public FakeConflictRadar WithBaseConflicts(string headCommit, params string[] files)
    {
        _baseConflicts[headCommit] = files;
        return this;
    }

    public Task<IReadOnlyList<string>> ReadBaseConflictsAsync(string repositoryPath, string baseCommit, string headCommit, CancellationToken cancellationToken)
    {
        _baseConflictReads.Enqueue((baseCommit, headCommit));
        return Task.FromResult(_baseConflicts.GetValueOrDefault(headCommit) ?? []);
    }

    public FakeConflictRadar WithLaneFiles(Guid laneId, params RadarChangedFile[] files)
    {
        _files[laneId.ToString("N")] = files;
        return this;
    }

    public FakeConflictRadar WithLaneOperation(Guid laneId, GitOperationKind operation, int conflicts)
    {
        _operations[laneId.ToString("N")] = (operation, conflicts);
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

    public async Task<RadarLaneChanges> ReadLaneAsync(RadarLaneQuery query, CancellationToken cancellationToken)
    {
        if (Interlocked.Exchange(ref _failNext, null) is { } failure)
        {
            throw failure;
        }

        if (_broken.TryGetValue(query.Key, out var broken))
        {
            throw broken;
        }

        _reads.Enqueue(query);
        if (Reading is { } reading)
        {
            await reading(query, cancellationToken);
        }

        var files = _files.GetValueOrDefault(query.Key) ?? [];
        var uncommitted = files.Any(static file => file.Uncommitted);
        var (operation, conflicts) = _operations.GetValueOrDefault(query.Key);
        return new RadarLaneChanges(
            query.Key,
            query.DisplayName,
            query.HeadCommit,
            query.BaseCommit,
            new GitDivergence(_behind.GetValueOrDefault(query.Key), files.Any(static file => file.Committed) ? 1 : 0),
            uncommitted,
            files,
            new Dictionary<string, GitFileDiff>(StringComparer.Ordinal),
            operation,
            conflicts);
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
