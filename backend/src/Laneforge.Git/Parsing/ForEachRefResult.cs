namespace Laneforge.Git.Parsing;

internal sealed record ForEachRefResult(IReadOnlyList<GitRef> Branches, string? CurrentBranch, string? OriginHeadBranch);
