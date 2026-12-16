using Laneforge.App.Abstraction.Jobs;
using Laneforge.App.Abstraction.Persistence;
using Laneforge.App.Persistence;
using Laneforge.App.Sessions.PendingInputs.Persistence;

namespace Laneforge.App.Sessions.PendingInputs.Prune;

internal sealed class PruneResolvedPendingInputs(IUnitOfWorkFactory units, IOptions<PendingInputPruneOptions> options, TimeProvider time) : IJobService
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        var cutoff = time.GetUtcNow() - options.Value.KeepResolved;
        var batchSize = options.Value.BatchSize;
        int removed;
        do
        {
            await using var unit = units.Begin();
            var batch = await unit.Store.ResolvedPendingInputs.ResolvedBefore(cutoff, batchSize).ToListAsync(cancellationToken);
            if (batch.Count == 0)
            {
                return;
            }

            for (var index = 0; index < batch.Count; index++)
            {
                unit.Store.ResolvedPendingInputs.Remove(batch[index]);
            }

            await unit.CommitAsync(cancellationToken);
            removed = batch.Count;
        }
        while (removed == batchSize);
    }
}
