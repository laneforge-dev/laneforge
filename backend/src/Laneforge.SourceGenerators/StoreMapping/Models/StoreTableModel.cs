namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreTableModel(
    string FullyQualifiedEntity,
    string Table,
    EquatableArray<StoreColumnModel> Columns,
    EquatableArray<StoreIndexModel> Indexes,
    EquatableArray<StoreForeignKeyModel> ForeignKeys,
    EquatableArray<StoreCheckModel> Checks);
