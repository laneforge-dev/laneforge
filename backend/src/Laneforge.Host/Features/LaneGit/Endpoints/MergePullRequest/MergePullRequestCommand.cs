using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Host.Features.LaneGit.Endpoints.MergePullRequest;

internal sealed record MergePullRequestCommand(
    Guid RepositoryId,
    string LaneId,
    PullRequestMergeMethodContract Method,
    bool DeleteBranch) : ICommand<LaneGitResultContract>;
