namespace Laneforge.Core.Git.Exceptions;

internal sealed class BaseBranchNotFoundException(string? requestedBranch)
    : RepositoryResolutionException(requestedBranch is null
        ? "Neither 'main' nor 'master' exists. Pass the base branch explicitly."
        : $"The base branch '{requestedBranch}' does not exist.")
{
    public string? RequestedBranch { get; } = requestedBranch;
}
