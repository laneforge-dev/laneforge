namespace Laneforge.SourceGenerators.Common.Diagnostics;

internal static class GeneratorDiagnostics
{
    private const string DependencyInjectionCategory = "Laneforge.DependencyInjection";

    private static readonly DiagnosticDescriptor AbstractImplementation = new(
        "LFDI001",
        "Service implementation is abstract",
        "Service implementation '{0}' must not be abstract",
        DependencyInjectionCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor IncompatibleServiceType = new(
        "LFDI002",
        "Service type is incompatible",
        "Service type '{0}' is not the implementation type, a base class, or an implemented interface of '{1}'",
        DependencyInjectionCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor DuplicateRegistration = new(
        "LFDI003",
        "Duplicate service registration",
        "Service type '{0}' with implementation '{1}' is registered more than once with lifetime '{2}'",
        DependencyInjectionCategory,
        DiagnosticSeverity.Warning,
        true);

    private static readonly DiagnosticDescriptor ConflictingLifetimes = new(
        "LFDI004",
        "Service registration has conflicting lifetimes",
        "Service type '{0}' with implementation '{1}' has conflicting lifetimes '{2}' and '{3}'",
        DependencyInjectionCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor RedundantAsSelf = new(
        "LFDI005",
        "asSelf requires an explicit service type",
        "'asSelf: true' requires an explicit service type for implementation '{0}'",
        DependencyInjectionCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor GenericArityMismatch = new(
        "LFDI006",
        "Open generic service registration has incompatible arity",
        "Open generic service type '{0}' and implementation '{1}' must have matching generic arity",
        DependencyInjectionCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor GenericImplementation = new(
        "LFDI007",
        "Generic implementation of an auto-registered interface",
        "Class '{0}' implements '{1}', whose implementations are registered automatically, but generic implementations are not supported",
        DependencyInjectionCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor EnumMemberWithoutText = new(
        "LFET001",
        "Enum member needs text",
        "Member '{0}.{1}' of an [EnumText] enum needs [Text(\"...\")]",
        DiagnosticCategory.EnumText,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor EnumTextEmpty = new(
        "LFET002",
        "Enum text is empty",
        "[Text] on '{0}.{1}' must not be empty",
        DiagnosticCategory.EnumText,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor EnumTextDuplicate = new(
        "LFET003",
        "Enum text is duplicated",
        "Text '{0}' is used by '{1}' and '{2}'",
        DiagnosticCategory.EnumText,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor TextOnNonEnumTextMember = new(
        "LFET004",
        "Text attribute has no effect",
        "[Text] on '{0}.{1}' has no effect without [EnumText] on the enum",
        DiagnosticCategory.EnumText,
        DiagnosticSeverity.Warning,
        true);

    private static readonly DiagnosticDescriptor EnumTextNotKebabCase = new(
        "LFET005",
        "Enum text is not lowercase kebab-case",
        "Text '{0}' of '{1}.{2}' must be lowercase kebab-case ([a-z0-9]+(-[a-z0-9]+)*)",
        DiagnosticCategory.EnumText,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor CommandMemberWithoutAttribute = new(
        "LFGC001",
        "Command member needs metadata",
        "Member '{0}.{1}' needs [GitCommand] / [GhCommand]",
        DiagnosticCategory.GitCommand,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor CommandWordsEmpty = new(
        "LFGC002",
        "Command words are empty",
        "Command words of '{0}.{1}' must not be empty",
        DiagnosticCategory.GitCommand,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor GhCommandUndoSupported = new(
        "LFGC003",
        "GitHub CLI command cannot be undone",
        "gh command '{0}.{1}' cannot be Supported; gh commands are never undone",
        DiagnosticCategory.GitCommand,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor FinalizeWithoutUndo = new(
        "LFGC004",
        "Finalize requires undo support",
        "'{0}.{1}' requires finalize but is not Supported; only reversible steps can be prepared and finalized",
        DiagnosticCategory.GitCommand,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor CommandEntryWithoutCommandProperty = new(
        "LFGC005",
        "Command entry is invalid",
        "Entry type '{0}' needs a property 'Command' of type '{1}'",
        DiagnosticCategory.GitCommand,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor CommandTextNotKebabCase = new(
        "LFGC006",
        "Generated command text is not lowercase kebab-case",
        "Member '{0}.{1}' generates text '{2}', which must be lowercase kebab-case ([a-z0-9]+(-[a-z0-9]+)*)",
        DiagnosticCategory.GitCommand,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor StorePropertyTypeUnsupported = new(
        "LFSM001", "Store property type is unsupported",
        "Property '{0}.{1}' has type '{2}', which the store cannot map",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreEnumWithoutText = new(
        "LFSM002", "Stored enum has no text mapping",
        "Enum '{0}' used by '{1}.{2}' needs [EnumText]",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreTableWithoutKey = new(
        "LFSM003", "Store table has no key",
        "Table '{0}' needs a property named 'Id' or at least one [StoreKey] property",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreIndexUnknownProperty = new(
        "LFSM004", "Store index names an unknown property",
        "Index '{0}' on '{1}' names '{2}', which is not a store column",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreForeignKeyTargetNotTable = new(
        "LFSM005", "Store foreign key target is not a table",
        "Foreign key '{0}.{1}' points to '{2}', which has no [StoreTable]",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreTableNameDuplicate = new(
        "LFSM006", "Store table name is duplicated",
        "Table name '{0}' is used by '{1}' and '{2}'",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreTableNotPartialSafe = new(
        "LFSM007", "Store entity shape is invalid",
        "Entity '{0}' must be a non-generic class with a public parameterless constructor",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreForeignKeyNotColumn = new(
        "LFSM008", "Store foreign key is not on a column",
        "Foreign key on '{0}.{1}' is not on a store column; it must be a public instance property with a supported type",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreIndexRedundant = new(
        "LFSM009", "Store index is redundant",
        "Index '{0}' on '{1}' is a leading-column prefix of {2}; remove it",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreForeignKeyTypeMismatch = new(
        "LFSM010", "Store foreign key type does not match the principal key",
        "Foreign key '{0}' has type '{1}', but '{2}' has {3} as its key",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreSqlUnknownPlaceholder = new(
        "LFSM011", "Store SQL names an unknown placeholder",
        "Placeholder '{{{0}}}' in '{1}' on '{2}' is neither a property of the table nor a [Text] member of an enum that the table stores and this assembly declares",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreIndexNameDuplicate = new(
        "LFSM012", "Store index name is duplicated",
        "Index name '{0}' is used on '{1}' and '{2}'; index names are unique per database",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreKeyOrderInvalid = new(
        "LFSM013", "Store key order is invalid",
        "Key '{1}' on '{0}' has Order {2}; composite key orders must be distinct and run from 0 to {3}",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Error, true);

    private static readonly DiagnosticDescriptor StoreForeignKeyNotIndexed = new(
        "LFSM014", "Store foreign key has no index",
        "Foreign key '{0}.{1}' is not the leading column of the key or of an index without a filter; add [StoreIndex] so lookups and cascades on '{2}' do not scan the table",
        DiagnosticCategory.StoreMapping, DiagnosticSeverity.Warning, true);

    private static readonly DiagnosticDescriptor EnumMapMemberMissing = new(
        "LFEM001", "Enum map has no target member",
        "'{0}.{1}' has no member with the same name in '{2}'; add it or give [EnumMap] a fallback",
        DiagnosticCategory.EnumMap, DiagnosticSeverity.Error, true);

    internal static DiagnosticDescriptor GetDescriptor(GeneratorDiagnosticKind kind) => kind switch
    {
        GeneratorDiagnosticKind.AbstractImplementation => AbstractImplementation,
        GeneratorDiagnosticKind.IncompatibleServiceType => IncompatibleServiceType,
        GeneratorDiagnosticKind.DuplicateRegistration => DuplicateRegistration,
        GeneratorDiagnosticKind.ConflictingLifetimes => ConflictingLifetimes,
        GeneratorDiagnosticKind.RedundantAsSelf => RedundantAsSelf,
        GeneratorDiagnosticKind.GenericArityMismatch => GenericArityMismatch,
        GeneratorDiagnosticKind.GenericImplementation => GenericImplementation,
        GeneratorDiagnosticKind.EnumMemberWithoutText => EnumMemberWithoutText,
        GeneratorDiagnosticKind.EnumTextEmpty => EnumTextEmpty,
        GeneratorDiagnosticKind.EnumTextDuplicate => EnumTextDuplicate,
        GeneratorDiagnosticKind.TextOnNonEnumTextMember => TextOnNonEnumTextMember,
        GeneratorDiagnosticKind.EnumTextNotKebabCase => EnumTextNotKebabCase,
        GeneratorDiagnosticKind.EnumMapMemberMissing => EnumMapMemberMissing,
        GeneratorDiagnosticKind.CommandMemberWithoutAttribute => CommandMemberWithoutAttribute,
        GeneratorDiagnosticKind.CommandWordsEmpty => CommandWordsEmpty,
        GeneratorDiagnosticKind.GhCommandUndoSupported => GhCommandUndoSupported,
        GeneratorDiagnosticKind.FinalizeWithoutUndo => FinalizeWithoutUndo,
        GeneratorDiagnosticKind.CommandEntryWithoutCommandProperty => CommandEntryWithoutCommandProperty,
        GeneratorDiagnosticKind.CommandTextNotKebabCase => CommandTextNotKebabCase,
        GeneratorDiagnosticKind.StorePropertyTypeUnsupported => StorePropertyTypeUnsupported,
        GeneratorDiagnosticKind.StoreEnumWithoutText => StoreEnumWithoutText,
        GeneratorDiagnosticKind.StoreTableWithoutKey => StoreTableWithoutKey,
        GeneratorDiagnosticKind.StoreIndexUnknownProperty => StoreIndexUnknownProperty,
        GeneratorDiagnosticKind.StoreForeignKeyTargetNotTable => StoreForeignKeyTargetNotTable,
        GeneratorDiagnosticKind.StoreTableNameDuplicate => StoreTableNameDuplicate,
        GeneratorDiagnosticKind.StoreTableNotPartialSafe => StoreTableNotPartialSafe,
        GeneratorDiagnosticKind.StoreForeignKeyNotColumn => StoreForeignKeyNotColumn,
        GeneratorDiagnosticKind.StoreIndexRedundant => StoreIndexRedundant,
        GeneratorDiagnosticKind.StoreForeignKeyTypeMismatch => StoreForeignKeyTypeMismatch,
        GeneratorDiagnosticKind.StoreSqlUnknownPlaceholder => StoreSqlUnknownPlaceholder,
        GeneratorDiagnosticKind.StoreIndexNameDuplicate => StoreIndexNameDuplicate,
        GeneratorDiagnosticKind.StoreKeyOrderInvalid => StoreKeyOrderInvalid,
        GeneratorDiagnosticKind.StoreForeignKeyNotIndexed => StoreForeignKeyNotIndexed,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
