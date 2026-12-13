namespace Laneforge.SourceGenerators.StoreMapping.Models;

internal readonly record struct StoreTableResult(
    StoreTableModel? Model,
    EquatableArray<GeneratorDiagnostic> Diagnostics);
