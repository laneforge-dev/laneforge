using Laneforge.SourceGenerators.Generators.Options.Enums;

namespace Laneforge.SourceGenerators.Generators.Options.Models;

internal readonly record struct OptionProperty(
    string Name,
    OptionPropertyKind Kind,
    OptionValueKind ValueKind,
    string ValueTypeName,
    OptionCollectionKind CollectionKind,
    string? NestedMethodName,
    bool CanSet);
