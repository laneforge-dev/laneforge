namespace Laneforge.Git.Exceptions;

public sealed class GitRemoteUnavailableException(string remote, string standardError)
    : LaneforgeException(LaneforgeErrorKind.Unavailable, "Remote unavailable", GitErrorCodes.RemoteUnavailable, $"Remote '{remote}' is not reachable: {standardError}")
{
    public string Remote { get; } = remote;
    public string StandardError { get; } = standardError;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "remote", remote }, { ErrorValues.Detail, standardError } };
}
