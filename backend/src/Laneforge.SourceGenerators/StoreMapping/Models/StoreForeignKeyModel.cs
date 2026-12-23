namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreForeignKeyModel(
    string Property,
    string Principal,
    StoreDelete OnDelete,
    string ColumnType,
    SourceLocation Location);
