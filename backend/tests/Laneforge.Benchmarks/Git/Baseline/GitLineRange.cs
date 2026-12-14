namespace Laneforge.Benchmarks.Git.Baseline;

internal sealed record GitLineRange(int Start, int End, bool IsInsertion = false)
{
    public bool Intersects(GitLineRange other) => Start <= other.End && other.Start <= End;
}
