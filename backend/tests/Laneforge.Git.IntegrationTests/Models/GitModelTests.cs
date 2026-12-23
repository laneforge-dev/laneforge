using Laneforge.Git.Models.Changes;
using Laneforge.Git.Models.History;

namespace Laneforge.Git.IntegrationTests.Models;

public sealed class GitModelTests
{
    [Theory]
    [InlineData(1, 5, 5, 9, true)]
    [InlineData(1, 5, 6, 9, false)]
    [InlineData(6, 9, 1, 5, false)]
    [InlineData(3, 4, 1, 9, true)]
    [InlineData(1, 9, 3, 4, true)]
    public void Line_ranges_intersect_when_they_share_a_line(int start, int end, int otherStart, int otherEnd, bool expected)
    {
        var range = new GitLineRange(start, end, false);
        var other = new GitLineRange(otherStart, otherEnd, true);

        range.Intersects(other).Should().Be(expected);
        other.Intersects(range).Should().Be(expected);
    }

    [Fact]
    public void Committed_range_has_both_revisions()
    {
        var range = GitDiffRange.Committed("base", "head");

        range.Should().Be(new GitDiffRange(GitDiffScope.Committed, "base", "head"));
    }

    [Fact]
    public void Working_tree_range_has_no_head_revision()
    {
        var range = GitDiffRange.WorkingTree("HEAD");

        range.Should().Be(new GitDiffRange(GitDiffScope.WorkingTree, "HEAD", null));
    }

    [Fact]
    public void Push_is_atomic_only_for_several_branches()
    {
        new GitPushRequest("origin", ["one"]).Atomic.Should().BeFalse();
        new GitPushRequest("origin", ["one", "two"]).Atomic.Should().BeTrue();
    }
}
