namespace Laneforge.Git.Exceptions;

public sealed class GitRemoteUnavailableException(string remote, string standardError)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "Remote unavailable", GitErrorCodes.RemoteUnavailable, $"Remote '{remote}' is not reachable: {standardError}")
{
    public string Remote { get; } = remote;
    public string StandardError { get; } = standardError;
}
