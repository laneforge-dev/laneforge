namespace Laneforge.SourceGenerators.EnumMap.Models;

internal readonly record struct EnumMapSet(
    string Namespace,
    string ClassName,
    string HintPrefix,
    EquatableArray<EnumMapModel> Maps,
    EquatableArray<GeneratorDiagnostic> Diagnostics);
