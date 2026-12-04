namespace Laneforge.SourceGenerators.Common.Enums;

internal enum GeneratorDiagnosticKind
{
    AbstractImplementation,
    IncompatibleServiceType,
    DuplicateRegistration,
    ConflictingLifetimes,
    RedundantAsSelf,
    GenericArityMismatch,
    GenericImplementation,
    UnsupportedOptionProperty,
    CyclicOptionType,
    InvalidOptionType,
    InitOnlyOptionProperty
}
