namespace Laneforge.SourceGenerators.GitCommand.Models;

internal readonly record struct CommandSetResult(
    CommandSetModel? Model,
    EquatableArray<GeneratorDiagnostic> Diagnostics);
