using Laneforge.Agents.Models.Events;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.Cleanup;
using Laneforge.App.Sessions.Models;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Sessions.Persistence;
using Laneforge.App.Sessions.Runtime;
using Laneforge.App.Workspaces.Lanes.Deletions.Persistence;
using Laneforge.App.Workspaces.Lanes.Models;
using Laneforge.App.Workspaces.Repositories.Persistence;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Workspaces.Models;

namespace Laneforge.App.Workspaces.Lanes.Deletions;

[ScopedService]
internal sealed class LaneDeletionPlanner(ILaneforgeStore store, LiveSessions liveSessions, PendingInputCoordinator pendingInputs, SessionCleanup sessions)
{
    private static readonly string PromptKind = AgentEventKinds.Of(new PromptSent("", []));

    public async Task<LaneDeletionPlan> PlanAsync(LaneRecord lane, CancellationToken cancellationToken)
    {
        var repository = await store.Repositories.GetAsync(lane.RepositoryId, cancellationToken);
        var deletion = await store.LaneDeletions.ForLaneAsync(lane.Id, cancellationToken);
        var laneSessions = await store.AgentSessions.ForLane(lane.Id).OrderBy(session => session.CreatedAt).ToListAsync(cancellationToken);
        var runs = new List<LaneDeletionRunPlan>(laneSessions.Count);
        foreach (var session in laneSessions)
        {
            var known = await store.ObservedCursors.PathsForAsync(session.Id, cancellationToken);
            var files = await sessions.FindFilesAsync(session, known, cancellationToken);
            var attachments = await store.Attachments.Where(attachment => attachment.SessionId == session.Id).CountAsync(cancellationToken);
            runs.Add(new LaneDeletionRunPlan(session, IsRunning(session), files, attachments));
        }

        var canRemoveWorktree = lane.Kind == LaneKind.Branch && lane.WorktreePath is { } path && Directory.Exists(path);
        return new LaneDeletionPlan(lane, repository, deletion, canRemoveWorktree, runs);
    }

    public async Task<bool> IsIdleAsync(LaneDeletionPlan plan, TimeSpan quietWindow, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var run in plan.Runs)
        {
            if (run.Running)
            {
                return false;
            }

            if (run.Session.Kind == AgentSessionKindContract.Managed)
            {
                continue;
            }

            if (!await HasCompletedTurnAsync(run.Session, cancellationToken) || !IsQuiet(run.Files, now.UtcDateTime - quietWindow))
            {
                return false;
            }
        }

        return true;
    }

    private bool IsRunning(AgentSessionRecord session) =>
        liveSessions.IsLive(session.Id)
        && session.Status is AgentSessionStatusContract.Starting or AgentSessionStatusContract.Running
        && pendingInputs.OpenFor(session.Id, null).Count == 0;

    private async Task<bool> HasCompletedTurnAsync(AgentSessionRecord session, CancellationToken cancellationToken)
    {
        if (session.LastResponseSequence is not { } completed)
        {
            return false;
        }

        var prompt = await store.AgentEvents.Where(agentEvent => agentEvent.SessionId == session.Id && agentEvent.Kind == PromptKind)
            .OrderByDescending(agentEvent => agentEvent.Sequence)
            .FirstOrDefaultAsync(cancellationToken);
        return prompt is null || completed >= prompt.Sequence;
    }

    private static bool IsQuiet(Laneforge.Agents.Models.Transcripts.AgentTranscriptFiles files, DateTime quietSince)
    {
        foreach (var path in files.Transcripts)
        {
            if (File.Exists(path) && File.GetLastWriteTimeUtc(path) > quietSince)
            {
                return false;
            }
        }

        return true;
    }
}
