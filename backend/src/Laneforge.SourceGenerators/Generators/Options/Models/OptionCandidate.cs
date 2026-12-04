namespace Laneforge.SourceGenerators.Generators.Options.Models;

internal readonly record struct OptionCandidate(
    OptionRegistration? Registration,
    EquatableArray<OptionBindingType> Types,
    EquatableArray<GeneratorDiagnostic> Diagnostics);
