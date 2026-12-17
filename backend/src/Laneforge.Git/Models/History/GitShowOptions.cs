namespace Laneforge.Git.Models.History;

public sealed record GitShowOptions(long MaxBytes)
{
    public static GitShowOptions Default { get; } = new(2 * 1024 * 1024);
}
