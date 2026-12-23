namespace Laneforge.Git.Models.History;

public readonly record struct GitLineRange(int Start, int End, bool IsInsertion)
{
    public bool Intersects(GitLineRange other) => Start <= other.End && other.Start <= End;
}
