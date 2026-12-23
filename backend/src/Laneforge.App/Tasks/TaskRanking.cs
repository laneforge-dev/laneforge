using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Tasks.Models;
using Laneforge.App.Tasks.Persistence;

namespace Laneforge.App.Tasks;

[ScopedService]
internal sealed class TaskRanking(IStoreSqlReader sql)
{
    public async Task<string> TopAsync(TaskItemStatus status, Guid excluded, CancellationToken cancellationToken) =>
        TaskRank.Between(null, await sql.FirstRankAsync(status, excluded, cancellationToken)).Value;

    public async Task<string> BottomAsync(TaskItemStatus status, Guid excluded, CancellationToken cancellationToken) =>
        TaskRank.Between(await sql.LastRankAsync(status, excluded, cancellationToken), null).Value;

    public async Task<string> BetweenAsync(TaskItemStatus status, Guid moved, TaskItemRecord? after, TaskItemRecord? before, CancellationToken cancellationToken)
    {
        var low = after?.Rank;
        var high = before?.Rank;
        if (low is null && high is null)
        {
            return await TopAsync(status, moved, cancellationToken);
        }

        if (high is null)
        {
            high = await sql.NextRankAsync(status, moved, low!, cancellationToken);
        }
        else if (low is null)
        {
            low = await sql.PreviousRankAsync(status, moved, high, cancellationToken);
        }
        else if (string.CompareOrdinal(low, high) >= 0)
        {
            high = await sql.NextRankAsync(status, moved, low, cancellationToken);
        }

        return TaskRank.Between(low, high).Value;
    }
}
