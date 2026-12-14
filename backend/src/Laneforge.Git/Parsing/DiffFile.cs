namespace Laneforge.Git.Parsing;

internal sealed record DiffFile(string Path, GitChangeKind Kind, int Additions, int Deletions, IReadOnlyList<GitLineRange> Hunks, bool IsBinary)
{
    public GitFileDiff ToPublic() => new(Path, Additions, Deletions, Hunks, IsBinary);
}
