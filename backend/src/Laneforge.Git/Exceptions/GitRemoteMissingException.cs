namespace Laneforge.Git.Exceptions;

public sealed class GitRemoteMissingException(string remote)
    : LaneforgeException(LaneforgeErrorKind.Invalid, "Remote not found", GitErrorCodes.NoRemote, $"Remote '{remote}' does not exist.")
{
    public string Remote { get; } = remote;
}
