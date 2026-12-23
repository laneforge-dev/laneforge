using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Models;
using Laneforge.Git.Models.Overlaps;

namespace Laneforge.App.Workspaces.Lanes.Files;

internal sealed record LaneFileTarget(RepositoryRecord Repository, LaneRecord Lane, string BaseBranch, string BaseCommit, string HeadCommit, RadarLaneChanges? Changes);
