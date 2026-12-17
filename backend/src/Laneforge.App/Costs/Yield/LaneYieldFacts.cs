namespace Laneforge.App.Costs.Yield;

internal sealed record LaneYieldFacts(int LaneCommits, int UnmergedCommits, bool HeadReverted, bool MergeReverted, bool BranchRemoved, bool Merged);
