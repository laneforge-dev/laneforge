using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.Contracts.Workspaces.Requests;

public sealed record MergePullRequestRequest(PullRequestMergeMethodContract Method, bool DeleteBranch);
