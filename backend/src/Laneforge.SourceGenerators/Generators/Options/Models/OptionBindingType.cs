namespace Laneforge.SourceGenerators.Generators.Options.Models;

internal readonly record struct OptionBindingType(
    string TypeName,
    string MethodName,
    EquatableArray<OptionProperty> Properties);
