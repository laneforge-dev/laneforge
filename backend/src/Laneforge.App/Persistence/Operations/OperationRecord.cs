namespace Laneforge.App.Persistence.Operations;

[StoreTable("operations")]
[StoreIndex(nameof(State))]
internal sealed class OperationRecord
{
    [StoreKey]
    public Guid Id { get; set; }

    public OperationState State { get; set; }

    public DateTimeOffset CreatedAt { get; set => field = value.ToUniversalTime(); }

    public DateTimeOffset UpdatedAt { get; set => field = value.ToUniversalTime(); }

    public int Attempts { get; set; }

    public string? LastError { get; set; }
}
