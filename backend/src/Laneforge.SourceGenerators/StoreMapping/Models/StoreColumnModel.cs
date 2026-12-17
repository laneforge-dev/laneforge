namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreColumnModel(
    string Property,
    string Column,
    string FullyQualifiedType,
    bool IsNullable,
    bool IsKey,
    int KeyOrder,
    bool IsAutoIncrement,
    string? DefaultSql,
    StoreValueType? Value);
