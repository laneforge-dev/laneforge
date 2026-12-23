namespace Laneforge.App.Persistence.Operations;

[StoreTable("operations")]
internal sealed class OperationRecord
{
    public Guid Id { get; set; }

    [StoreIndex]
    public OperationState State { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }

    public int Attempts { get; set; }

    public string? LastError { get; set; }
}
