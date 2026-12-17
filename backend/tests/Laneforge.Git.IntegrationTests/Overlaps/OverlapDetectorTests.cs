using Laneforge.Git.Overlaps;

namespace Laneforge.Git.IntegrationTests.Overlaps;

public sealed class OverlapDetectorTests
{
    private static RadarLaneChanges Lane(string name, params (string Path, GitChangeKind Kind, GitLineRange[] Hunks, bool Binary)[] files) =>
        new(
            name + "-key",
            name,
            "head",
            "base",
            new GitDivergence(0, 1),
            false,
            [.. files.Select(file => new RadarChangedFile(file.Path, file.Kind, true, false, 1, 0))],
            files.ToDictionary(file => file.Path, file => new GitFileDiff(file.Path, 1, 0, file.Hunks, file.Binary)));

    [Fact]
    public void Added_in_two_lanes_is_high()
    {
        var overlaps = OverlapDetector.Detect([Lane("feature-b", ("a.txt", GitChangeKind.Added, [], false)), Lane("feature-a", ("a.txt", GitChangeKind.Added, [], false))]);

        overlaps.Should().ContainSingle().Which.Should().Match<RadarOverlap>(overlap =>
            overlap.Risk == RadarOverlapRisk.High && overlap.Summary.Text == "Added in feature-a and feature-b" && overlap.Lanes[0].Key == "feature-a-key");
    }

    [Fact]
    public void Deleted_and_changed()
    {
        var overlaps = OverlapDetector.Detect([
            Lane("feature-a", ("a.txt", GitChangeKind.Deleted, [], false)),
            Lane("feature-b", ("a.txt", GitChangeKind.Modified, [new GitLineRange(1, 2, false)], false))]);

        overlaps.Single().Summary.Text.Should().Be("Deleted in feature-a, changed in feature-b");
    }

    [Fact]
    public void Binary_in_both()
    {
        var overlaps = OverlapDetector.Detect([
            Lane("feature-a", ("a.bin", GitChangeKind.Modified, [], true)),
            Lane("feature-b", ("a.bin", GitChangeKind.Modified, [], true))]);

        overlaps.Single().Summary.Text.Should().Be("Binary file changed in feature-a and feature-b");
    }

    [Fact]
    public void Intersecting_hunks_are_high()
    {
        var overlaps = OverlapDetector.Detect([
            Lane("feature-a", ("a.cs", GitChangeKind.Modified, [new GitLineRange(10, 14, false)], false)),
            Lane("feature-b", ("a.cs", GitChangeKind.Modified, [new GitLineRange(8, 20, false)], false))]);

        overlaps.Single().Summary.Text.Should().Be("feature-a and feature-b edit lines 10–14");
    }

    [Fact]
    public void Separate_edits_are_low_and_sorted_after_high()
    {
        var overlaps = OverlapDetector.Detect([
            Lane("feature-a", ("a.cs", GitChangeKind.Modified, [new GitLineRange(1, 2, false)], false), ("b.txt", GitChangeKind.Added, [], false)),
            Lane("feature-b", ("a.cs", GitChangeKind.Modified, [new GitLineRange(30, 30, false)], false), ("b.txt", GitChangeKind.Added, [], false))]);

        overlaps.Select(overlap => overlap.Path).Should().Equal("b.txt", "a.cs");
        overlaps[1].Should().Match<RadarOverlap>(overlap => overlap.Risk == RadarOverlapRisk.Low && overlap.Summary.Text == "Separate edits in feature-a and feature-b: lines 1–2, line 30");
    }

    [Fact]
    public void Single_lane_files_are_not_overlaps()
    {
        OverlapDetector.Detect([Lane("feature-a", ("a.txt", GitChangeKind.Added, [], false))]).Should().BeEmpty();
    }
}
