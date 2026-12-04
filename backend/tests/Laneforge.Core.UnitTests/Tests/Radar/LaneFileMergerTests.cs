namespace Laneforge.Core.UnitTests.Tests.Radar;

public sealed class LaneFileMergerTests
{
    [Theory]
    [InlineData(FileChangeKind.Modified, null, FileChangeKind.Modified)]
    [InlineData(FileChangeKind.Added, null, FileChangeKind.Added)]
    [InlineData(FileChangeKind.Deleted, null, FileChangeKind.Deleted)]
    [InlineData(null, FileChangeKind.Modified, FileChangeKind.Modified)]
    [InlineData(null, FileChangeKind.Added, FileChangeKind.Added)]
    [InlineData(null, FileChangeKind.Deleted, FileChangeKind.Deleted)]
    [InlineData(FileChangeKind.Added, FileChangeKind.Modified, FileChangeKind.Added)]
    [InlineData(FileChangeKind.Modified, FileChangeKind.Deleted, FileChangeKind.Deleted)]
    [InlineData(FileChangeKind.Added, FileChangeKind.Deleted, FileChangeKind.Deleted)]
    [InlineData(FileChangeKind.Deleted, FileChangeKind.Added, FileChangeKind.Modified)]
    [InlineData(FileChangeKind.Modified, FileChangeKind.Modified, FileChangeKind.Modified)]
    internal void Merge_Should_UseEffectiveChangeKind_When_PathIsCommittedAndOrUncommitted(
        FileChangeKind? committed,
        FileChangeKind? uncommitted,
        FileChangeKind expected)
    {
        var merged = LaneFileMerger.Merge(Changes(committed), Changes(uncommitted));

        merged.Should().Equal(new ChangedFile("src/App.cs", expected, committed is not null, uncommitted is not null));
    }

    [Fact]
    public void Merge_Should_ReturnOneEntryPerPathSortedOrdinally_When_SourcesOverlap()
    {
        var merged = LaneFileMerger.Merge(
            [new GitFileChange("src/b.cs", FileChangeKind.Modified), new GitFileChange("README.md", FileChangeKind.Modified)],
            [new GitFileChange("src/b.cs", FileChangeKind.Modified), new GitFileChange("docs/a.md", FileChangeKind.Added)]);

        merged.Select(file => (file.Path, file.Committed, file.Uncommitted)).Should().Equal(
            ("README.md", true, false),
            ("docs/a.md", false, true),
            ("src/b.cs", true, true));
    }

    [Fact]
    public void Merge_Should_ReturnEmpty_When_NothingChanged()
    {
        LaneFileMerger.Merge([], []).Should().BeEmpty();
    }

    private static IReadOnlyList<GitFileChange> Changes(FileChangeKind? kind) =>
        kind is { } value ? [new GitFileChange("src/App.cs", value)] : [];
}
