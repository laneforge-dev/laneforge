using System.Text;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Tasks.Exceptions;
using Laneforge.App.Tasks.Models;

namespace Laneforge.App.Tasks.Persistence;

internal static class TaskQueries
{
    public const int BatchSize = 500;

    private const string RankScope =
        $"SELECT {TaskItemColumns.Rank} FROM {TaskItemTable.Name} WHERE {TaskItemColumns.Status} = @status AND {TaskItemColumns.ArchivedAt} IS NULL AND {TaskItemColumns.DeletedAt} IS NULL AND {TaskItemColumns.Id} <> @excluded";

    public static IQueryable<TaskItemRecord> Active(this IQueryable<TaskItemRecord> tasks) =>
        tasks.Where(task => task.ArchivedAt == null && task.DeletedAt == null);

    public static Task<bool> AnyInRepositoryAsync(this IQueryable<TaskItemRecord> tasks, Guid repositoryId, CancellationToken cancellationToken) =>
        tasks.AnyAsync(task => task.RepositoryId == repositoryId, cancellationToken);

    public static async Task<TaskItemRecord> GetAsync(this IQueryable<TaskItemRecord> tasks, Guid taskId, CancellationToken cancellationToken) =>
        await tasks.FirstOrDefaultAsync(task => task.Id == taskId, cancellationToken) ?? throw new TaskNotFoundException(taskId);

    public static Task<IReadOnlyList<TaskItemRecord>> ActiveAsync(this IQueryable<TaskItemRecord> tasks, Guid? repositoryId, CancellationToken cancellationToken) =>
        repositoryId is { } repository
            ? tasks.Active().Where(task => task.RepositoryId == repository).ToListAsync(cancellationToken)
            : tasks.Active().ToListAsync(cancellationToken);

    public static async Task<IReadOnlyList<TaskItemRecord>> ByIdsAsync(this IQueryable<TaskItemRecord> tasks, IReadOnlyList<Guid> ids, CancellationToken cancellationToken)
    {
        var result = new List<TaskItemRecord>(ids.Count);
        for (var start = 0; start < ids.Count; start += BatchSize)
        {
            var batch = Slice(ids, start);
            result.AddRange(await tasks.Where(task => batch.Contains(task.Id)).ToListAsync(cancellationToken));
        }

        return result;
    }

    public static async Task<IReadOnlyList<TaskLabelAssignmentRecord>> ForTasksAsync(this IQueryable<TaskLabelAssignmentRecord> assignments, IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        var result = new List<TaskLabelAssignmentRecord>();
        for (var start = 0; start < taskIds.Count; start += BatchSize)
        {
            var batch = Slice(taskIds, start);
            result.AddRange(await assignments.Where(assignment => batch.Contains(assignment.TaskId)).ToListAsync(cancellationToken));
        }

        return result;
    }

    public static async Task<IReadOnlyList<TaskLaneRecord>> ForTasksAsync(this IQueryable<TaskLaneRecord> links, IReadOnlyList<Guid> taskIds, CancellationToken cancellationToken)
    {
        var result = new List<TaskLaneRecord>();
        for (var start = 0; start < taskIds.Count; start += BatchSize)
        {
            var batch = Slice(taskIds, start);
            result.AddRange(await links.Where(link => batch.Contains(link.TaskId)).ToListAsync(cancellationToken));
        }

        return result;
    }

    public static async Task<IReadOnlyList<TaskLaneRecord>> ForLaneAsync(this IQueryable<TaskLaneRecord> links, Guid laneId, CancellationToken cancellationToken)
    {
        var result = new List<TaskLaneRecord>(await links.Where(link => link.LaneId == laneId).ToListAsync(cancellationToken));
        result.Sort(static (left, right) => left.Position.CompareTo(right.Position));
        return result;
    }

    public static async Task<IReadOnlyList<TaskItemRecord>> LinkedToLaneAsync(this ILaneforgeStore store, Guid laneId, CancellationToken cancellationToken)
    {
        var links = await store.TaskLanes.ForLaneAsync(laneId, cancellationToken);
        if (links.Count == 0)
        {
            return [];
        }

        var ids = new List<Guid>(links.Count);
        foreach (var link in links)
        {
            ids.Add(link.TaskId);
        }

        var rows = await store.Tasks.ByIdsAsync(ids, cancellationToken);
        var result = new List<TaskItemRecord>(rows.Count);
        foreach (var id in ids)
        {
            foreach (var row in rows)
            {
                if (row.Id == id && row.DeletedAt is null)
                {
                    result.Add(row);
                    break;
                }
            }
        }

        return result;
    }

    public static Task<IReadOnlyList<TaskItemRecord>> ArchivableAsync(this IQueryable<TaskItemRecord> tasks, DateTimeOffset changedBefore, int take, CancellationToken cancellationToken) =>
        tasks.Active()
            .Where(task => (task.Status == TaskItemStatus.Done || task.Status == TaskItemStatus.Cancelled) && task.StatusChangedAt <= changedBefore)
            .Take(take)
            .ToListAsync(cancellationToken);

    public static Task<IReadOnlyList<TaskItemRecord>> PurgeableAsync(this IQueryable<TaskItemRecord> tasks, DateTimeOffset deletedBefore, int take, CancellationToken cancellationToken) =>
        tasks.Where(task => task.DeletedAt != null && task.DeletedAt <= deletedBefore)
            .Take(take)
            .ToListAsync(cancellationToken);

    public static async Task<TaskPage> PageAsync(
        this IQueryable<TaskItemRecord> tasks,
        IStoreSqlReader sql,
        TaskPageKind kind,
        Guid? repositoryId,
        TaskListCursor? after,
        int take,
        CancellationToken cancellationToken)
    {
        var column = kind == TaskPageKind.Archived ? TaskItemColumns.ArchivedAt : TaskItemColumns.DeletedAt;
        var parameters = new List<StoreParameter>(4) { new("@take", (long)take + 1) };
        var query = new StringBuilder($"SELECT {TaskItemColumns.Id}, ").Append(column).Append($" FROM {TaskItemTable.Name} WHERE ");
        query.Append(kind == TaskPageKind.Archived
            ? $"{TaskItemColumns.ArchivedAt} IS NOT NULL AND {TaskItemColumns.DeletedAt} IS NULL"
            : $"{TaskItemColumns.DeletedAt} IS NOT NULL");
        if (repositoryId is { } repository)
        {
            query.Append($" AND {TaskItemColumns.RepositoryId} = @repository_id");
            parameters.Add(new StoreParameter("@repository_id", repository));
        }

        if (after is { } cursor)
        {
            query.Append(" AND (").Append(column).Append($", {TaskItemColumns.Id}) < (@after_at, @after_id)");
            parameters.Add(new StoreParameter("@after_at", cursor.At));
            parameters.Add(new StoreParameter("@after_id", cursor.Id));
        }

        query.Append(" ORDER BY ").Append(column).Append($" DESC, {TaskItemColumns.Id} DESC LIMIT @take");
        var keys = await sql.QueryAsync(query.ToString(), parameters, ReadCursor, cancellationToken);
        var count = Math.Min(keys.Count, take);
        if (count == 0)
        {
            return new TaskPage([], null);
        }

        var ids = new List<Guid>(count);
        for (var index = 0; index < count; index++)
        {
            ids.Add(keys[index].Id);
        }

        var rows = await tasks.ByIdsAsync(ids, cancellationToken);
        var byId = new Dictionary<Guid, TaskItemRecord>(rows.Count);
        foreach (var row in rows)
        {
            byId[row.Id] = row;
        }

        var page = new List<TaskItemRecord>(count);
        foreach (var id in ids)
        {
            if (byId.TryGetValue(id, out var row))
            {
                page.Add(row);
            }
        }

        return new TaskPage(page, keys.Count > take ? keys[count - 1] : null);
    }

    public static async Task<string?> FirstRankAsync(this IStoreSqlReader sql, TaskItemStatus status, Guid excluded, CancellationToken cancellationToken) =>
        await RankAsync(sql, $"{RankScope} ORDER BY {TaskItemColumns.Rank} LIMIT 1", status, excluded, null, cancellationToken);

    public static async Task<string?> LastRankAsync(this IStoreSqlReader sql, TaskItemStatus status, Guid excluded, CancellationToken cancellationToken) =>
        await RankAsync(sql, $"{RankScope} ORDER BY {TaskItemColumns.Rank} DESC LIMIT 1", status, excluded, null, cancellationToken);

    public static async Task<string?> NextRankAsync(this IStoreSqlReader sql, TaskItemStatus status, Guid excluded, string rank, CancellationToken cancellationToken) =>
        await RankAsync(sql, $"{RankScope} AND {TaskItemColumns.Rank} > @rank ORDER BY {TaskItemColumns.Rank} LIMIT 1", status, excluded, rank, cancellationToken);

    public static async Task<string?> PreviousRankAsync(this IStoreSqlReader sql, TaskItemStatus status, Guid excluded, string rank, CancellationToken cancellationToken) =>
        await RankAsync(sql, $"{RankScope} AND {TaskItemColumns.Rank} < @rank ORDER BY {TaskItemColumns.Rank} DESC LIMIT 1", status, excluded, rank, cancellationToken);

    private static async Task<string?> RankAsync(IStoreSqlReader sql, string query, TaskItemStatus status, Guid excluded, string? rank, CancellationToken cancellationToken)
    {
        var parameters = new List<StoreParameter>(3)
        {
            new("@status", status.ToText()),
            new("@excluded", excluded)
        };
        if (rank is not null)
        {
            parameters.Add(new StoreParameter("@rank", rank));
        }

        var rows = await sql.QueryAsync(query, parameters, ReadRank, cancellationToken);
        return rows.Count > 0 ? rows[0] : null;
    }

    private static List<Guid> Slice(IReadOnlyList<Guid> ids, int start)
    {
        var end = Math.Min(start + BatchSize, ids.Count);
        var batch = new List<Guid>(end - start);
        for (var index = start; index < end; index++)
        {
            batch.Add(ids[index]);
        }

        return batch;
    }

    private static string ReadRank(ref StoreRowReader row) => row.Get<string>(0);

    private static TaskListCursor ReadCursor(ref StoreRowReader row) => new(row.Get<DateTimeOffset>(1), row.Get<Guid>(0));
}
