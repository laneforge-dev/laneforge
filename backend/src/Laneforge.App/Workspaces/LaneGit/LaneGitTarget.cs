using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;

namespace Laneforge.App.Workspaces.LaneGit;

internal sealed record LaneGitTarget(RepositoryRecord Repository, LaneRecord Lane, string WorktreePath, string Branch, string BaseBranch);
