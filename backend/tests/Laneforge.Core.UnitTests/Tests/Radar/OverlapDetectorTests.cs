namespace Laneforge.Core.UnitTests.Tests.Radar;

public sealed class OverlapDetectorTests
{
    [Fact]
    public void Detect_Should_ReturnNoOverlap_When_FileIsInOnlyOneLane()
    {
        var overlaps = OverlapDetector.Detect([Lane("a", "x.cs"), Lane("b", "y.cs")]);

        overlaps.Should().BeEmpty();
    }

    [Fact]
    public void Detect_Should_ComparePathsCaseSensitively_When_CasingDiffers()
    {
        var overlaps = OverlapDetector.Detect([Lane("a", "Readme.md"), Lane("b", "README.md")]);

        overlaps.Should().BeEmpty();
    }

    [Fact]
    public void Detect_Should_SortOverlapLanesByName_When_LanesShareAFile()
    {
        var overlaps = OverlapDetector.Detect([Lane("zeta", "x.cs"), Lane("alpha", "x.cs")]);

        overlaps.Should().ContainSingle().Which.Lanes.Select(lane => lane.LaneName).Should().Equal("alpha", "zeta");
    }

    [Fact]
    public void Detect_Should_ReportHighRisk_When_HunksIntersect()
    {
        var overlaps = OverlapDetector.Detect([
            WithHunks(Lane("a", "x.cs"), "x.cs", new GitLineRange(30, 48)),
            WithHunks(Lane("b", "x.cs"), "x.cs", new GitLineRange(36, 60))
        ]);

        var overlap = overlaps.Should().ContainSingle().Subject;
        overlap.Risk.Should().Be(OverlapRisk.High);
        overlap.Summary.Should().Be("Both lanes edit lines 36–48");
    }

    [Fact]
    public void Detect_Should_DescribeAnInsertionPoint_When_BothLanesInsertAtTheSameSpot()
    {
        var overlaps = OverlapDetector.Detect([
            WithHunks(Lane("a", "x.cs"), "x.cs", new GitLineRange(1, 1, IsInsertion: true)),
            WithHunks(Lane("b", "x.cs"), "x.cs", new GitLineRange(1, 1, IsInsertion: true))
        ]);

        overlaps.Should().ContainSingle().Which.Summary.Should().Be("Both lanes insert after line 1");
    }

    [Fact]
    public void Detect_Should_ReportLowRisk_When_HunksAreDisjoint()
    {
        var overlaps = OverlapDetector.Detect([
            WithHunks(Lane("a", "x.cs"), "x.cs", new GitLineRange(4, 9)),
            WithHunks(Lane("b", "x.cs"), "x.cs", new GitLineRange(120, 140))
        ]);

        var overlap = overlaps.Should().ContainSingle().Subject;
        overlap.Risk.Should().Be(OverlapRisk.Low);
        overlap.Summary.Should().Be("Separate edits: lines 4–9, lines 120–140");
    }

    [Fact]
    public void Detect_Should_ReportHighRisk_When_FileIsAddedInBothLanes()
    {
        Lane Added(string name) => Lane(name, "x.cs") with
        {
            ChangedFiles = [new ChangedFile("x.cs", FileChangeKind.Added, true, false)]
        };

        var overlap = OverlapDetector.Detect([Added("a"), Added("b")]).Should().ContainSingle().Subject;

        overlap.Risk.Should().Be(OverlapRisk.High);
        overlap.Summary.Should().Be("Added in both lanes");
    }

    [Fact]
    public void Detect_Should_OrderHighRiskFirst_When_OverlapsHaveDifferentRisk()
    {
        var overlaps = OverlapDetector.Detect([
            WithHunks(WithHunks(Lane("a", "a.cs", "z.cs"), "a.cs", new GitLineRange(1, 2)), "z.cs", new GitLineRange(5, 5)),
            WithHunks(WithHunks(Lane("b", "a.cs", "z.cs"), "a.cs", new GitLineRange(10, 12)), "z.cs", new GitLineRange(5, 5))
        ]);

        overlaps.Select(overlap => (overlap.Path, overlap.Risk)).Should().Equal(("z.cs", OverlapRisk.High), ("a.cs", OverlapRisk.Low));
        overlaps[0].Summary.Should().Be("Both lanes edit line 5");
    }

    private static Lane WithHunks(Lane lane, string path, params GitLineRange[] hunks) =>
        lane with
        {
            Diffs = new Dictionary<string, GitFileDiff>(lane.Diffs, StringComparer.Ordinal)
            {
                [path] = new GitFileDiff(path, hunks.Length, 0, hunks, false)
            }
        };

    private static Lane Lane(string name, params string[] paths) =>
        new(
            $"branch:{name}",
            name,
            LaneKind.Branch,
            name,
            null,
            false,
            "0000000",
            1,
            0,
            false,
            [.. paths.Select(path => new ChangedFile(path, FileChangeKind.Modified, true, false))],
            null);
}
