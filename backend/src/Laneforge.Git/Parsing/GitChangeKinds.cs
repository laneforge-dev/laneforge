namespace Laneforge.Git.Parsing;

internal static class GitChangeKinds
{
    public static GitChangeKind Of(byte status) => status switch
    {
        (byte)'A' => GitChangeKind.Added,
        (byte)'D' => GitChangeKind.Deleted,
        _ => GitChangeKind.Modified
    };
}
