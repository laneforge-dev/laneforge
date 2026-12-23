namespace Laneforge.Git.Models.Transactions;

public readonly record struct GitOperationId(Guid Value)
{
    public override string ToString() => Value.ToString("N");
}
