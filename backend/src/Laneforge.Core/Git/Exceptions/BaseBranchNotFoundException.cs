namespace Laneforge.Core.Git.Exceptions;

internal sealed class BaseBranchNotFoundException(string? requestedBranch)
    : RepositoryResolutionException(requestedBranch is null
        ? "No branch with commits was found to use as the base branch. Pass the base branch explicitly."
        : $"The base branch '{requestedBranch}' does not exist.")
{
    public string? RequestedBranch { get; } = requestedBranch;
}
