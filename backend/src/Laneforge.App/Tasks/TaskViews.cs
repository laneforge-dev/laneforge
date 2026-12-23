using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Attachments.Persistence;
using Laneforge.App.Mappers;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.PendingInputs;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;
using Laneforge.Contracts.Tasks.Models;

namespace Laneforge.App.Tasks;

[ScopedService]
internal sealed class TaskViews(ILaneforgeStore store, PendingInputs pendingInputs)
{
    public async Task<TaskContract> ToContractAsync(TaskItemRecord task, CancellationToken cancellationToken)
    {
        var contracts = await ToContractsAsync([task], cancellationToken);
        return contracts[0];
    }

    public async Task<IReadOnlyList<TaskContract>> ToContractsAsync(IReadOnlyList<TaskItemRecord> tasks, CancellationToken cancellationToken)
    {
        if (tasks.Count == 0)
        {
            return [];
        }

        var taskIds = new List<Guid>(tasks.Count);
        var sessionIds = new HashSet<Guid>();
        foreach (var task in tasks)
        {
            taskIds.Add(task.Id);
            AddIfPresent(sessionIds, task.CreatedBySessionId);
            AddIfPresent(sessionIds, task.UpdatedBySessionId);
        }

        var labels = await LabelsAsync(taskIds, cancellationToken);
        var lanes = await LanesAsync(taskIds, cancellationToken);
        var attachments = await AttachmentsAsync(taskIds, cancellationToken);
        var provenance = await ProvenanceAsync(sessionIds, cancellationToken);
        var waitingLanes = WaitingLanes();
        var result = new TaskContract[tasks.Count];
        for (var index = 0; index < tasks.Count; index++)
        {
            var task = tasks[index];
            IReadOnlyList<Guid> laneIds = lanes.TryGetValue(task.Id, out var linked) ? linked : [];
            IReadOnlyList<TaskLabelContract> taskLabels = labels.TryGetValue(task.Id, out var found) ? found : [];
            IReadOnlyList<TaskAttachmentContract> taskAttachments = attachments.TryGetValue(task.Id, out var files) ? files : [];
            result[index] = Mapper.Map(
                task,
                taskLabels,
                laneIds,
                taskAttachments,
                AnyWaiting(laneIds, waitingLanes),
                Find(provenance, task.CreatedBySessionId),
                Find(provenance, task.UpdatedBySessionId));
        }

        return result;
    }

    private async Task<Dictionary<Guid, List<TaskLabelContract>>> LabelsAsync(IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        var assignments = await store.TaskLabelAssignments.ForTasksAsync(taskIds, cancellationToken);
        var labelIds = new HashSet<Guid>();
        foreach (var assignment in assignments)
        {
            labelIds.Add(assignment.LabelId);
        }

        var labels = await store.TaskLabels.ByIdsAsync([.. labelIds], cancellationToken);
        var byId = new Dictionary<Guid, TaskLabelContract>(labels.Count);
        foreach (var label in labels)
        {
            byId[label.Id] = Mapper.Map(label);
        }

        var result = new Dictionary<Guid, List<TaskLabelContract>>();
        foreach (var assignment in assignments)
        {
            if (!byId.TryGetValue(assignment.LabelId, out var label))
            {
                continue;
            }

            if (!result.TryGetValue(assignment.TaskId, out var list))
            {
                list = [];
                result[assignment.TaskId] = list;
            }

            list.Add(label);
        }

        foreach (var list in result.Values)
        {
            list.Sort(static (left, right) => string.CompareOrdinal(left.Name, right.Name));
        }

        return result;
    }

    private async Task<Dictionary<Guid, List<Guid>>> LanesAsync(IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        var links = await store.TaskLanes.ForTasksAsync(taskIds, cancellationToken);
        var ordered = new List<TaskLaneRecord>(links);
        ordered.Sort(static (left, right) => left.LinkedAt.CompareTo(right.LinkedAt));
        var result = new Dictionary<Guid, List<Guid>>();
        foreach (var link in ordered)
        {
            if (!result.TryGetValue(link.TaskId, out var list))
            {
                list = [];
                result[link.TaskId] = list;
            }

            list.Add(link.LaneId);
        }

        return result;
    }

    private async Task<Dictionary<Guid, List<TaskAttachmentContract>>> AttachmentsAsync(IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, List<TaskAttachmentContract>>();
        var links = await store.TaskAttachmentLinksAsync(taskIds, cancellationToken);
        if (links.Count == 0)
        {
            return result;
        }

        var attachmentIds = new List<Guid>(links.Count);
        foreach (var link in links)
        {
            attachmentIds.Add(link.AttachmentId);
        }

        var rows = new List<AttachmentRecord>(await store.InAsync(attachmentIds, cancellationToken));
        rows.Sort(static (left, right) => left.CreatedAt != right.CreatedAt ? left.CreatedAt.CompareTo(right.CreatedAt) : left.Id.CompareTo(right.Id));
        var byId = new Dictionary<Guid, AttachmentRecord>(rows.Count);
        foreach (var row in rows)
        {
            byId[row.Id] = row;
        }

        var owners = new Dictionary<Guid, List<Guid>>();
        foreach (var link in links)
        {
            if (!owners.TryGetValue(link.AttachmentId, out var tasks))
            {
                tasks = [];
                owners[link.AttachmentId] = tasks;
            }

            tasks.Add(link.TaskId);
        }

        foreach (var row in rows)
        {
            foreach (var taskId in owners[row.Id])
            {
                if (!result.TryGetValue(taskId, out var list))
                {
                    list = [];
                    result[taskId] = list;
                }

                list.Add(Mapper.Map(Mapper.Map(row)));
            }
        }

        return result;
    }

    private async Task<Dictionary<Guid, TaskProvenanceContract>> ProvenanceAsync(HashSet<Guid> sessionIds, CancellationToken cancellationToken)
    {
        var result = new Dictionary<Guid, TaskProvenanceContract>(sessionIds.Count);
        if (sessionIds.Count == 0)
        {
            return result;
        }

        var ids = new List<Guid>(sessionIds);
        var sessions = await store.AgentSessions.Where(session => ids.Contains(session.Id)).ToListAsync(cancellationToken);
        var laneIds = new List<Guid>(sessions.Count);
        foreach (var session in sessions)
        {
            laneIds.Add(session.LaneId);
        }

        var lanes = await store.Lanes.Where(lane => laneIds.Contains(lane.Id)).ToListAsync(cancellationToken);
        var laneNames = new Dictionary<Guid, string>(lanes.Count);
        foreach (var lane in lanes)
        {
            laneNames[lane.Id] = lane.Name;
        }

        foreach (var session in sessions)
        {
            result[session.Id] = new TaskProvenanceContract(session.Id, session.AgentId.Value, laneNames.GetValueOrDefault(session.LaneId));
        }

        return result;
    }

    private HashSet<Guid> WaitingLanes()
    {
        var waiting = new HashSet<Guid>();
        foreach (var entry in pendingInputs.ListOpen(null))
        {
            waiting.Add(entry.LaneId);
        }

        return waiting;
    }

    private static bool AnyWaiting(IReadOnlyList<Guid> laneIds, HashSet<Guid> waiting)
    {
        foreach (var laneId in laneIds)
        {
            if (waiting.Contains(laneId))
            {
                return true;
            }
        }

        return false;
    }

    private static TaskProvenanceContract? Find(Dictionary<Guid, TaskProvenanceContract> provenance, Guid? sessionId) =>
        sessionId is { } id && provenance.TryGetValue(id, out var found) ? found : null;

    private static void AddIfPresent(HashSet<Guid> ids, Guid? id)
    {
        if (id is { } value)
        {
            ids.Add(value);
        }
    }
}
