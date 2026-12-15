using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.LaneGit.PullRequests.Merge;

public sealed record MergePullRequestCommand(Guid RepositoryId, Guid LaneId, PullRequestMergeMethodContract Method, bool DeleteBranch) : ICommand<LaneGitResultContract>;
