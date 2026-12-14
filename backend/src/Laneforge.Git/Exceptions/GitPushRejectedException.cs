namespace Laneforge.Git.Exceptions;

public sealed class GitPushRejectedException(string remote, string branch, string standardError)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Push rejected", GitErrorCodes.PushRejected, $"Push of '{branch}' to '{remote}' was rejected: {standardError}")
{
    public string Remote { get; } = remote;
    public string Branch { get; } = branch;
    public string StandardError { get; } = standardError;
}
