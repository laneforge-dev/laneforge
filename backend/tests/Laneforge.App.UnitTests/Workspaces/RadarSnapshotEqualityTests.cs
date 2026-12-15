using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Radar;
using Laneforge.Contracts.Workspaces.Models;
using Laneforge.Git.Models.History;
using Laneforge.Git.Models.Overlaps;
using Laneforge.Git.Models.Status;

namespace Laneforge.App.UnitTests.Workspaces;

public sealed class RadarSnapshotEqualityTests
{
    private static readonly Guid RepositoryId = Guid.NewGuid();
    private readonly LaneRecord _lane = new() { Id = Guid.NewGuid(), RepositoryId = RepositoryId, Kind = LaneKind.Branch, Name = "a", Branch = "lf/a" };
    private readonly RadarLaneChanges _changes = new("k", "a", "head", "base", new GitDivergence(0, 1), false, [], new Dictionary<string, GitFileDiff>());

    [Fact]
    public void Same_lanes_and_cached_changes_are_equal() =>
        RadarSnapshotEquality.Same(Snapshot(new RadarLane(_lane, _changes, false)), Snapshot(new RadarLane(_lane, _changes, false))).Should().BeTrue();

    [Fact]
    public void New_changes_differ() =>
        RadarSnapshotEquality.Same(Snapshot(new RadarLane(_lane, _changes, false)), Snapshot(new RadarLane(_lane, _changes with { HeadCommit = "next" }, false))).Should().BeFalse();

    [Fact]
    public void A_pending_deletion_differs() =>
        RadarSnapshotEquality.Same(Snapshot(new RadarLane(_lane, _changes, false)), Snapshot(new RadarLane(_lane, _changes, true))).Should().BeFalse();

    [Fact]
    public void A_new_error_differs() =>
        RadarSnapshotEquality.Same(Snapshot(), Snapshot() with { Error = "Base branch 'main' was not found." }).Should().BeFalse();

    private static RadarSnapshot Snapshot(params RadarLane[] lanes) => new(RepositoryId, "main", "base", lanes, [], null);
}
