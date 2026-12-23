namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreIndexModel(
    string Name,
    EquatableArray<string> Properties,
    bool IsUnique,
    string? Filter,
    SourceLocation Location);
