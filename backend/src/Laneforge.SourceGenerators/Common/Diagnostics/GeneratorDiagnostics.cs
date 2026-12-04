namespace Laneforge.SourceGenerators.Common.Diagnostics;

internal static class GeneratorDiagnostics
{
    private const string DependencyInjectionCategory = "Laneforge.DependencyInjection";
    private const string OptionsCategory = "Laneforge.Options";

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

    private static readonly DiagnosticDescriptor UnsupportedOptionProperty = new(
        "LFOPT001",
        "Option property type is not supported",
        "Property '{0}.{1}' has type '{2}', which option binding does not support",
        OptionsCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor CyclicOptionType = new(
        "LFOPT002",
        "Option type contains itself",
        "Property '{0}.{1}' makes option type '{2}' contain itself",
        OptionsCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor InvalidOptionType = new(
        "LFOPT003",
        "Option type is invalid",
        "Option type '{0}' must be a non-abstract, non-generic class with a public parameterless constructor",
        OptionsCategory,
        DiagnosticSeverity.Error,
        true);

    private static readonly DiagnosticDescriptor InitOnlyOptionProperty = new(
        "LFOPT004",
        "Option property is init-only",
        "Property '{0}.{1}' is init-only, which option binding can't set; use a regular setter",
        OptionsCategory,
        DiagnosticSeverity.Error,
        true);

    internal static DiagnosticDescriptor GetDescriptor(GeneratorDiagnosticKind kind) => kind switch
    {
        GeneratorDiagnosticKind.AbstractImplementation => AbstractImplementation,
        GeneratorDiagnosticKind.IncompatibleServiceType => IncompatibleServiceType,
        GeneratorDiagnosticKind.DuplicateRegistration => DuplicateRegistration,
        GeneratorDiagnosticKind.ConflictingLifetimes => ConflictingLifetimes,
        GeneratorDiagnosticKind.RedundantAsSelf => RedundantAsSelf,
        GeneratorDiagnosticKind.GenericArityMismatch => GenericArityMismatch,
        GeneratorDiagnosticKind.GenericImplementation => GenericImplementation,
        GeneratorDiagnosticKind.UnsupportedOptionProperty => UnsupportedOptionProperty,
        GeneratorDiagnosticKind.CyclicOptionType => CyclicOptionType,
        GeneratorDiagnosticKind.InvalidOptionType => InvalidOptionType,
        GeneratorDiagnosticKind.InitOnlyOptionProperty => InitOnlyOptionProperty,
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };
}
