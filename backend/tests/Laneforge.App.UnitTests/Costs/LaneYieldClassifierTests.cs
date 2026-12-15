using Laneforge.App.Costs.Yield;
using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.UnitTests.Costs;

public sealed class LaneYieldClassifierTests
{
    [Theory]
    [InlineData(0, 0, false, false, true, false, LaneYieldContract.Abandoned)]
    [InlineData(0, 0, false, false, false, false, LaneYieldContract.Ambiguous)]
    [InlineData(2, 1, false, false, false, true, LaneYieldContract.Productive)]
    [InlineData(2, 1, false, false, true, false, LaneYieldContract.Abandoned)]
    [InlineData(2, 1, false, false, false, false, LaneYieldContract.Ambiguous)]
    [InlineData(1, 0, true, false, false, false, LaneYieldContract.Reverted)]
    [InlineData(2, 0, true, false, false, false, LaneYieldContract.Ambiguous)]
    [InlineData(2, 0, false, true, false, false, LaneYieldContract.Reverted)]
    [InlineData(2, 0, false, false, false, false, LaneYieldContract.Productive)]
    public void Classifies_every_branch(int laneCommits, int unmerged, bool headReverted, bool mergeReverted, bool branchRemoved, bool merged, LaneYieldContract expected) =>
        LaneYieldClassifier.Classify(new LaneYieldFacts(laneCommits, unmerged, headReverted, mergeReverted, branchRemoved, merged)).Should().Be(expected);
}
