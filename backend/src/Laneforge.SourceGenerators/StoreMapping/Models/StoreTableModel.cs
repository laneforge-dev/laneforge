namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreTableModel(
    string FullyQualifiedEntity,
    string Namespace,
    string Name,
    bool IsPublic,
    string Table,
    string? KeyType,
    EquatableArray<StoreColumnModel> Columns,
    EquatableArray<StoreIndexModel> Indexes,
    EquatableArray<StoreForeignKeyModel> ForeignKeys,
    EquatableArray<StoreCheckModel> Checks);
