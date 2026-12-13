namespace Laneforge.SourceGenerators.Common.Diagnostics;

internal enum GeneratorDiagnosticKind
{
    AbstractImplementation,
    IncompatibleServiceType,
    DuplicateRegistration,
    ConflictingLifetimes,
    RedundantAsSelf,
    GenericArityMismatch,
    GenericImplementation,
    EnumMemberWithoutText,
    EnumTextEmpty,
    EnumTextDuplicate,
    TextOnNonEnumTextMember,
    EnumTextNotKebabCase,
    CommandMemberWithoutAttribute,
    CommandWordsEmpty,
    GhCommandUndoSupported,
    FinalizeWithoutUndo,
    CommandEntryWithoutCommandProperty,
    CommandTextNotKebabCase,
    StorePropertyTypeUnsupported,
    StoreEnumWithoutText,
    StoreTableWithoutKey,
    StoreIndexUnknownProperty,
    StoreForeignKeyTargetNotTable,
    StoreTableNameDuplicate,
    StoreTableNotPartialSafe
}
