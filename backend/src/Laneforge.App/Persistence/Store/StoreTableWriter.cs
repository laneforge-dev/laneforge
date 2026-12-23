namespace Laneforge.App.Persistence.Store;

internal abstract class StoreTableWriter
{
    public abstract void Apply(StoreChangeKind kind, object entity);
}
