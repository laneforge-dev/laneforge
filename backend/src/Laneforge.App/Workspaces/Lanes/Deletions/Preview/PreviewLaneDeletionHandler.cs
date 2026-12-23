using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Workspaces.Lanes.Persistence;
using Laneforge.Contracts.Workspaces.Models;
using Mediator;

namespace Laneforge.App.Workspaces.Lanes.Deletions.Preview;

internal sealed class PreviewLaneDeletionHandler(ILaneforgeStore store, LaneDeletionPlanner planner)
    : IQueryHandler<PreviewLaneDeletionQuery, LaneDeletionPreviewContract>
{
    public async ValueTask<LaneDeletionPreviewContract> Handle(PreviewLaneDeletionQuery query, CancellationToken cancellationToken)
    {
        var lane = await store.Lanes.GetActiveAsync(query.RepositoryId, query.LaneId, cancellationToken);
        var plan = await planner.PlanAsync(lane, cancellationToken);
        var runs = new LaneDeletionRunContract[plan.Runs.Count];
        for (var index = 0; index < runs.Length; index++)
        {
            var run = plan.Runs[index];
            runs[index] = new LaneDeletionRunContract(
                run.Session.Id,
                run.Session.AgentId.Value,
                run.Session.Title,
                run.Running,
                run.Files.Transcripts,
                run.Files.Leftovers,
                run.Attachments);
        }

        return new LaneDeletionPreviewContract(lane.Id, lane.WorktreePath, lane.Branch, plan.CanRemoveWorktree, plan.Deletion?.Status, runs);
    }
}
