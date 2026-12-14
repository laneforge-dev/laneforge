using Laneforge.Git.Models.Commands;
using Laneforge.Git.Models.Transactions;

namespace Laneforge.App.Persistence.Operations;

[StoreTable("operation_steps")]
[StoreForeignKey(nameof(OperationId), typeof(OperationRecord), OnDelete = StoreDelete.Cascade)]
[StoreIndex(nameof(OperationId), nameof(Phase), nameof(Ordinal), IsUnique = true)]
internal sealed class OperationStepRecord
{
    [StoreKey(AutoIncrement = true)]
    public long Id { get; set; }

    public Guid OperationId { get; set; }

    public int Ordinal { get; set; }

    public GitJournalPhase Phase { get; set; }

    public GitCommand Command { get; set; }

    public string Payload { get; set; } = "";

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }
}
