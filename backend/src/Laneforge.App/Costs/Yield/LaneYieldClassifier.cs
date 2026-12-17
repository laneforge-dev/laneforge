using Laneforge.Contracts.Costs.Models;

namespace Laneforge.App.Costs.Yield;

internal static class LaneYieldClassifier
{
    public static LaneYieldContract Classify(LaneYieldFacts facts)
    {
        if (facts.LaneCommits == 0)
        {
            return facts.BranchRemoved ? LaneYieldContract.Abandoned : LaneYieldContract.Ambiguous;
        }

        if (facts.UnmergedCommits > 0)
        {
            return facts.Merged ? LaneYieldContract.Productive
                : facts.BranchRemoved ? LaneYieldContract.Abandoned
                : LaneYieldContract.Ambiguous;
        }

        if (facts.HeadReverted)
        {
            return facts.LaneCommits == 1 ? LaneYieldContract.Reverted : LaneYieldContract.Ambiguous;
        }

        return facts.MergeReverted ? LaneYieldContract.Reverted : LaneYieldContract.Productive;
    }
}
