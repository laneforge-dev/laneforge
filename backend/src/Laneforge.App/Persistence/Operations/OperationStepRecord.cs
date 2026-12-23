using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.Transactions;

namespace Laneforge.App.Persistence.Operations;

[StoreTable("operation_steps")]
internal sealed class OperationStepRecord
{
    public long Id { get; set; }

    [StoreForeignKey(typeof(OperationRecord), OnDelete = StoreDelete.Cascade)]
    [StoreIndex(With = [nameof(Phase), nameof(Ordinal)], IsUnique = true)]
    public Guid OperationId { get; set; }

    public int Ordinal { get; set; }

    public GitJournalPhase Phase { get; set; }

    public GitCommand Command { get; set; }

    public string Payload { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set; }
}
