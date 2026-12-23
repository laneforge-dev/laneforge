namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreColumnModel(
    string Property,
    string Column,
    string FullyQualifiedType,
    string SqlType,
    bool IsNullable,
    bool IsKey,
    int KeyOrder,
    bool IsRowId,
    StoreValueType? Value);
