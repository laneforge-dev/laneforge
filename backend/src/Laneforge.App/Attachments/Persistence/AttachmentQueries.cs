using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Attachments.Models;
using Laneforge.App.Persistence;

namespace Laneforge.App.Attachments.Persistence;

internal static class AttachmentQueries
{
    public const int BatchSize = 500;

    public const string UnreferencedBeforeSql = """
                                                SELECT a.id FROM attachments a
                                                WHERE a.created_at < @cutoff
                                                  AND NOT EXISTS (SELECT 1 FROM session_attachments s WHERE s.attachment_id = a.id)
                                                  AND NOT EXISTS (SELECT 1 FROM task_attachments t WHERE t.attachment_id = a.id)
                                                ORDER BY a.created_at
                                                LIMIT @take
                                                """;

    public static IQueryable<AttachmentRecord> ForSession(this ILaneforgeStore store, Guid sessionId) =>
        from link in store.SessionAttachments
        where link.SessionId == sessionId
        join attachment in store.Attachments on link.AttachmentId equals attachment.Id
        select attachment;

    public static IQueryable<AttachmentRecord> ForTask(this ILaneforgeStore store, Guid taskId) =>
        from link in store.TaskAttachments
        where link.TaskId == taskId
        join attachment in store.Attachments on link.AttachmentId equals attachment.Id
        orderby attachment.CreatedAt, attachment.Id
        select attachment;

    public static Task<int> CountForSessionAsync(this ILaneforgeStore store, Guid sessionId, CancellationToken cancellationToken) =>
        store.SessionAttachments.Where(link => link.SessionId == sessionId).CountAsync(cancellationToken);

    public static async Task<bool> IsLinkedAsync(this ILaneforgeStore store, Guid attachmentId, CancellationToken cancellationToken) =>
        await store.SessionAttachments.AnyAsync(link => link.AttachmentId == attachmentId, cancellationToken)
        || await store.TaskAttachments.AnyAsync(link => link.AttachmentId == attachmentId, cancellationToken);

    public static Task<HashSet<Guid>> LinkedToSessionsAsync(this ILaneforgeStore store, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken) =>
        store.LinkedToOtherSessionsAsync(attachmentIds, Guid.Empty, cancellationToken);

    public static async Task<HashSet<Guid>> LinkedToOtherSessionsAsync(this ILaneforgeStore store, IReadOnlyList<Guid> attachmentIds, Guid sessionId, CancellationToken cancellationToken)
    {
        var linked = new HashSet<Guid>();
        foreach (var batch in Batches(attachmentIds))
        {
            foreach (var link in await store.SessionAttachments.Where(link => batch.Contains(link.AttachmentId) && link.SessionId != sessionId).ToListAsync(cancellationToken))
            {
                linked.Add(link.AttachmentId);
            }
        }

        return linked;
    }

    public static async Task<bool> AnyOwnedBySessionOnlyAsync(this ILaneforgeStore store, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        var linked = await store.LinkedToSessionsAsync(attachmentIds, cancellationToken);
        if (linked.Count == 0)
        {
            return false;
        }

        var shared = new List<Guid>(linked);
        foreach (var batch in Batches(shared))
        {
            foreach (var link in await store.TaskAttachments.Where(link => batch.Contains(link.AttachmentId)).ToListAsync(cancellationToken))
            {
                linked.Remove(link.AttachmentId);
            }
        }

        return linked.Count > 0;
    }

    public static Task<HashSet<Guid>> LinkedAnywhereAsync(this ILaneforgeStore store, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken) =>
        store.LinkedAnywhereExceptAsync(attachmentIds, Guid.Empty, cancellationToken);

    public static async Task<HashSet<Guid>> LinkedAnywhereExceptAsync(this ILaneforgeStore store, IReadOnlyList<Guid> attachmentIds, Guid sessionId, CancellationToken cancellationToken)
    {
        var linked = await store.LinkedToOtherSessionsAsync(attachmentIds, sessionId, cancellationToken);
        foreach (var batch in Batches(attachmentIds))
        {
            foreach (var link in await store.TaskAttachments.Where(link => batch.Contains(link.AttachmentId)).ToListAsync(cancellationToken))
            {
                linked.Add(link.AttachmentId);
            }
        }

        return linked;
    }

    public static async Task<IReadOnlyList<TaskAttachmentRecord>> TaskAttachmentLinksAsync(this ILaneforgeStore store, IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        var links = new List<TaskAttachmentRecord>();
        foreach (var batch in Batches(taskIds))
        {
            links.AddRange(await store.TaskAttachments.Where(link => batch.Contains(link.TaskId)).ToListAsync(cancellationToken));
        }

        return links;
    }

    public static async Task<IReadOnlyList<AttachmentRecord>> InAsync(this ILaneforgeStore store, IReadOnlyList<Guid> attachmentIds, CancellationToken cancellationToken)
    {
        if (attachmentIds.Count == 0)
        {
            return [];
        }

        var rows = new List<AttachmentRecord>(attachmentIds.Count);
        foreach (var batch in Batches(attachmentIds))
        {
            rows.AddRange(await store.Attachments.Where(attachment => batch.Contains(attachment.Id)).ToListAsync(cancellationToken));
        }

        return rows;
    }

    private static IEnumerable<List<Guid>> Batches(IReadOnlyList<Guid> ids)
    {
        for (var start = 0; start < ids.Count; start += BatchSize)
        {
            var batch = new List<Guid>(Math.Min(BatchSize, ids.Count - start));
            for (var index = start; index < ids.Count && index < start + BatchSize; index++)
            {
                batch.Add(ids[index]);
            }

            yield return batch;
        }
    }
}
