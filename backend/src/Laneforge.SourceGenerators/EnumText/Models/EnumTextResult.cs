namespace Laneforge.SourceGenerators.EnumText.Models;

internal readonly record struct EnumTextResult(
    EnumTextModel? Model,
    EquatableArray<GeneratorDiagnostic> Diagnostics);
