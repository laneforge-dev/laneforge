using Laneforge.App.Live.Models;
using Laneforge.App.Persistence;

namespace Laneforge.App.Live.Messages;

internal static class LiveMessageQueries
{
    public static Task<IReadOnlyList<LiveMessageRecord>> QueuedAsync(this IQueryable<LiveMessageRecord> messages, Guid sessionId, CancellationToken cancellationToken) =>
        messages.Where(message => message.SessionId == sessionId && message.State == LiveMessageState.Queued)
            .OrderBy(message => message.CreatedAt)
            .ToListAsync(cancellationToken);

    public static async Task<IReadOnlyList<LiveMessageRecord>> QueuedForAsync(this IQueryable<LiveMessageRecord> messages, IReadOnlyCollection<Guid> sessionIds, CancellationToken cancellationToken)
    {
        if (sessionIds.Count == 0)
        {
            return [];
        }

        var queued = await messages.Where(message => message.State == LiveMessageState.Queued)
            .OrderBy(message => message.CreatedAt)
            .ToListAsync(cancellationToken);
        var wanted = sessionIds as IReadOnlySet<Guid> ?? new HashSet<Guid>(sessionIds);
        var result = new List<LiveMessageRecord>();
        foreach (var message in queued)
        {
            if (wanted.Contains(message.SessionId))
            {
                result.Add(message);
            }
        }

        return result;
    }

    public static Task<int> DeleteForSessionAsync(this IQueryable<LiveMessageRecord> messages, Guid sessionId, CancellationToken cancellationToken) =>
        messages.Where(message => message.SessionId == sessionId).ExecuteDeleteAsync(cancellationToken);
}
