using Laneforge.Testing.Texts;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class RadarSnapshotComparerTests
{
    private static readonly Guid RepositoryId = Guid.NewGuid();
    private readonly LaneRecord _lane = new() { Id = Guid.NewGuid(), RepositoryId = RepositoryId, Kind = LaneKind.Branch, Name = "a", Branch = "lf/a" };
    private readonly RadarLaneChanges _changes = new("k", "a", "head", "base", new GitDivergence(0, 1), false, [], new Dictionary<string, GitFileDiff>());

    [Fact]
    public void Same_lanes_and_cached_changes_are_equal() =>
        RadarSnapshotComparer.Instance.Equals(Snapshot(new RadarLane(_lane, _changes, false)), Snapshot(new RadarLane(_lane, _changes, false))).Should().BeTrue();

    [Fact]
    public void New_changes_differ() =>
        RadarSnapshotComparer.Instance.Equals(Snapshot(new RadarLane(_lane, _changes, false)), Snapshot(new RadarLane(_lane, _changes with { HeadCommit = "next" }, false))).Should().BeFalse();

    [Fact]
    public void A_pending_deletion_differs() =>
        RadarSnapshotComparer.Instance.Equals(Snapshot(new RadarLane(_lane, _changes, false)), Snapshot(new RadarLane(_lane, _changes, true))).Should().BeFalse();

    [Fact]
    public void New_base_conflicts_differ() =>
        RadarSnapshotComparer.Instance.Equals(
            Snapshot(new RadarLane(_lane, _changes, false, BaseConflicts: [])),
            Snapshot(new RadarLane(_lane, _changes, false, BaseConflicts: ["src/app.cs"]))).Should().BeFalse();

    [Fact]
    public void The_same_base_conflicts_are_equal() =>
        RadarSnapshotComparer.Instance.Equals(
            Snapshot(new RadarLane(_lane, _changes, false, BaseConflicts: ["src/app.cs"])),
            Snapshot(new RadarLane(_lane, _changes, false, BaseConflicts: ["src/app.cs"]))).Should().BeTrue();

    [Fact]
    public void A_new_error_differs() =>
        RadarSnapshotComparer.Instance.Equals(Snapshot(), Snapshot() with { Error = TestText.Of("Base branch 'main' was not found.") }).Should().BeFalse();

    [Fact]
    public void Another_repository_differs() =>
        RadarSnapshotComparer.Instance.Equals(Snapshot(), Snapshot() with { RepositoryId = Guid.NewGuid() }).Should().BeFalse();

    [Fact]
    public void A_lane_that_stays_unreadable_is_equal_until_its_error_changes()
    {
        var before = Snapshot(new RadarLane(_lane, _changes with { }, false, TestText.Of("missing")));

        RadarSnapshotComparer.Instance.Equals(before, Snapshot(new RadarLane(_lane, _changes with { }, false, TestText.Of("missing")))).Should().BeTrue();
        RadarSnapshotComparer.Instance.Equals(before, Snapshot(new RadarLane(_lane, _changes with { }, false, TestText.Of("locked")))).Should().BeFalse();
        RadarSnapshotComparer.Instance.GetHashCode(before).Should().Be(RadarSnapshotComparer.Instance.GetHashCode(Snapshot(new RadarLane(_lane, _changes, false, TestText.Of("missing")))));
    }

    private static RadarSnapshot Snapshot(params RadarLane[] lanes) => new(RepositoryId, "main", "base", lanes, [], null);
}
