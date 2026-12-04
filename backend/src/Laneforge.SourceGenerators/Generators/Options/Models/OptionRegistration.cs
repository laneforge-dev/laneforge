namespace Laneforge.SourceGenerators.Generators.Options.Models;

internal readonly record struct OptionRegistration(
    string TypeName,
    string SectionName,
    string MethodName);
