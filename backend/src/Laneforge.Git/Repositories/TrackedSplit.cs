namespace Laneforge.Git.Repositories;

internal sealed record TrackedSplit(IReadOnlyList<string> Tracked, IReadOnlyList<string> Untracked);
