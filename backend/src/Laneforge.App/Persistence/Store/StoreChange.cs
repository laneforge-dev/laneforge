namespace Laneforge.App.Persistence.Store;

internal readonly record struct StoreChange(StoreChangeKind Kind, StoreTableWriter Table, object Entity);
