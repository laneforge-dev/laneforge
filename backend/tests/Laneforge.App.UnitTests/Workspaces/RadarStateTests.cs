using Laneforge.App.Runtime.CacheKeys;
using Laneforge.App.UnitTests.Sessions;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class RadarStateTests
{
    private static readonly Guid RepositoryId = Guid.NewGuid();

    private readonly FakeTimeProvider _time = new(DateTimeOffset.Parse("2026-01-01T00:00:00Z", System.Globalization.CultureInfo.InvariantCulture));
    private readonly RadarState _state;
    private readonly LaneRecord _lane = new() { Id = Guid.NewGuid(), RepositoryId = RepositoryId, Kind = LaneKind.Branch, Name = "a", Branch = "lf/a" };
    private readonly RadarLaneChanges _changes = new("k", "a", "head", "base", new GitDivergence(0, 1), false, [], new Dictionary<string, GitFileDiff>());

    public RadarStateTests()
    {
        _state = new RadarState(RuntimeServices.Caches(_time));
    }

    [Fact]
    public void The_first_snapshot_replaces_nothing_and_is_stored()
    {
        var snapshot = Snapshot(new RadarLane(_lane, _changes, false));

        _state.TryReplace(snapshot).Should().BeTrue();
        _state.Find(RepositoryId).Should().BeSameAs(snapshot);
    }

    [Fact]
    public void An_equal_snapshot_is_not_replaced()
    {
        var first = Snapshot(new RadarLane(_lane, _changes, false));
        _state.TryReplace(first);

        _state.TryReplace(Snapshot(new RadarLane(_lane, _changes, false))).Should().BeFalse();
        _state.Find(RepositoryId).Should().BeSameAs(first);
    }

    [Fact]
    public void A_changed_snapshot_replaces_the_old_one()
    {
        _state.TryReplace(Snapshot(new RadarLane(_lane, _changes, false)));
        var changed = Snapshot(new RadarLane(_lane, _changes with { HeadCommit = "next" }, false));

        _state.TryReplace(changed).Should().BeTrue();
        _state.Find(RepositoryId).Should().BeSameAs(changed);
    }

    [Fact]
    public void Forget_removes_the_snapshot()
    {
        _state.TryReplace(Snapshot());

        _state.Forget(RepositoryId);

        _state.Find(RepositoryId).Should().BeNull();
    }

    [Fact]
    public void Lane_changes_are_cached_by_the_full_key()
    {
        var key = new LaneChangesKey(_lane.Id, "head", "base", "merge-base", 1);
        _state.SetChanges(key, _changes);

        _state.TryGetChanges(key, out var cached).Should().BeTrue();
        cached.Should().BeSameAs(_changes);
        _state.TryGetChanges(key with { DirtyStamp = 2 }, out _).Should().BeFalse();
        _state.TryGetChanges(key with { HeadCommit = "other" }, out _).Should().BeFalse();
        _state.TryGetChanges(key with { BaseCommit = "other" }, out _).Should().BeFalse();
    }

    [Fact]
    public void Lane_changes_expire_after_their_lifetime()
    {
        var key = new LaneChangesKey(_lane.Id, "head", "base", "merge-base", 1);
        _state.SetChanges(key, _changes);

        _time.Advance(TimeSpan.FromMinutes(31));

        _state.TryGetChanges(key, out _).Should().BeFalse();
    }

    [Fact]
    public void Merge_bases_are_cached_per_commit_pair()
    {
        var pair = new MergeBaseKey("head", "base");
        _state.SetMergeBase(pair, "fork");

        _state.TryGetMergeBase(pair, out var mergeBase).Should().BeTrue();
        mergeBase.Should().Be("fork");
        _state.TryGetMergeBase(new MergeBaseKey("base", "head"), out _).Should().BeFalse();
    }

    [Fact]
    public void Merge_base_of_a_commit_with_itself_is_known_without_a_read()
    {
        _state.TryGetMergeBase(new MergeBaseKey("head", "head"), out var mergeBase).Should().BeTrue();

        mergeBase.Should().Be("head");
    }

    private static RadarSnapshot Snapshot(params RadarLane[] lanes) => new(RepositoryId, "main", "base", lanes, [], null);
}
