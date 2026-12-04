namespace Laneforge.Core.Git.Models;

/// <summary>A 1-based line range in the base file. An insertion is a pure addition that sits after line <see cref="Start"/>.</summary>
internal sealed record GitLineRange(int Start, int End, bool IsInsertion = false)
{
    public bool Intersects(GitLineRange other) => Start <= other.End && other.Start <= End;
}
