using Laneforge.Contracts.Features.LaneGit.Models;

namespace Laneforge.Contracts.Features.LaneGit.Endpoints.MergePullRequest;

public sealed record MergePullRequestRequest(PullRequestMergeMethodContract Method, bool DeleteBranch);
