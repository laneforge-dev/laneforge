using Laneforge.Core.Lanes;

namespace Laneforge.Core.UnitTests.Tests.Lanes;

public sealed class LaneIdsTests
{
    [Theory]
    [InlineData("main")]
    [InlineData("lf/feature")]
    [InlineData("feature/nested/name")]
    public void BranchId_Should_RoundTrip(string branch)
    {
        var laneId = LaneIds.ForBranch(branch);

        laneId.Should().Be($"branch:{branch}");
        LaneIds.TryGetBranch(laneId, out var parsed).Should().BeTrue();
        parsed.Should().Be(branch);
    }

    [Theory]
    [InlineData("")]
    [InlineData("branch:")]
    [InlineData("main")]
    [InlineData("worktree:/repo")]
    public void TryGetBranch_Should_ReturnFalse_When_IdIsNotABranch(string laneId)
    {
        LaneIds.TryGetBranch(laneId, out var branch).Should().BeFalse();
        branch.Should().BeEmpty();
    }

    [Fact]
    public void ForBranch_Should_RejectEmptyBranch()
    {
        var act = () => LaneIds.ForBranch(string.Empty);

        act.Should().Throw<ArgumentException>();
    }
}
