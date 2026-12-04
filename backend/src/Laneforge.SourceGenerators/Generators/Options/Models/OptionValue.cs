using Laneforge.SourceGenerators.Generators.Options.Enums;

namespace Laneforge.SourceGenerators.Generators.Options.Models;

internal readonly record struct OptionValue(
    OptionValueKind Kind,
    string TypeName);
