using Laneforge.Git.Overlaps;

namespace Laneforge.Git.IntegrationTests.Overlaps;

public sealed class LaneFileMergerTests
{
    [Theory]
    [InlineData(null, GitChangeKind.Deleted, GitChangeKind.Deleted)]
    [InlineData(GitChangeKind.Added, GitChangeKind.Modified, GitChangeKind.Added)]
    [InlineData(GitChangeKind.Deleted, GitChangeKind.Added, GitChangeKind.Modified)]
    [InlineData(GitChangeKind.Modified, null, GitChangeKind.Modified)]
    [InlineData(null, GitChangeKind.Added, GitChangeKind.Added)]
    public void Effective_kind(GitChangeKind? committed, GitChangeKind? uncommitted, GitChangeKind expected) =>
        LaneFileMerger.EffectiveKind(committed, uncommitted).Should().Be(expected);

    [Fact]
    public void Merges_flags_counts_and_sorts()
    {
        var files = LaneFileMerger.Merge(
            [new GitFileChange("b.txt", GitChangeKind.Modified)],
            [new GitFileChange("a.txt", GitChangeKind.Added), new GitFileChange("b.txt", GitChangeKind.Modified)],
            new Dictionary<string, GitFileDiff> { ["b.txt"] = new("b.txt", 2, 1, [], false) });

        files.Should().Equal(
            new RadarChangedFile("a.txt", GitChangeKind.Added, false, true, 0, 0),
            new RadarChangedFile("b.txt", GitChangeKind.Modified, true, true, 2, 1));
    }
}
