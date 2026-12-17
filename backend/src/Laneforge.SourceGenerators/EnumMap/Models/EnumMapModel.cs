namespace Laneforge.SourceGenerators.EnumMap.Models;

internal readonly record struct EnumMapModel(
    string Source,
    string Target,
    string? Fallback,
    EquatableArray<string> Members);
