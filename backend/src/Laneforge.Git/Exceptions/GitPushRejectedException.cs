namespace Laneforge.Git.Exceptions;

public sealed class GitPushRejectedException(string remote, string branch, string standardError)
    : LaneforgeException(LaneforgeErrorKind.Conflict, "Push rejected", GitErrorCodes.PushRejected, $"Push of '{branch}' to '{remote}' was rejected: {standardError}")
{
    public string Remote { get; } = remote;
    public string Branch { get; } = branch;
    public string StandardError { get; } = standardError;
    public override IReadOnlyDictionary<string, string> Values { get; } = new ErrorValues { { "remote", remote }, { "branch", branch }, { ErrorValues.Detail, standardError } };
}
