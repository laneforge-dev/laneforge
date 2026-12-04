using Laneforge.SourceGenerators.Generators.Options.Enums;
using Laneforge.SourceGenerators.Generators.Options.Models;

namespace Laneforge.SourceGenerators.Generators.Options;

internal sealed class OptionTypeCollector(SourceLocation location, CancellationToken cancellationToken)
{
    private readonly List<OptionBindingType> _types = [];
    private readonly HashSet<string> _completed = new(StringComparer.Ordinal);
    private readonly HashSet<string> _inProgress = new(StringComparer.Ordinal);
    private readonly ImmutableArray<GeneratorDiagnostic>.Builder _diagnostics =
        ImmutableArray.CreateBuilder<GeneratorDiagnostic>();

    internal EquatableArray<OptionBindingType> Types => new([.. _types]);

    internal EquatableArray<GeneratorDiagnostic> Diagnostics => new(_diagnostics.ToImmutable());

    internal string Collect(INamedTypeSymbol type)
    {
        var typeName = TypeNames.FullyQualified(type);
        var methodName = "Bind" + TypeNames.ToIdentifier(TypeNames.Readable(typeName));

        if (_completed.Contains(methodName))
        {
            return methodName;
        }

        _inProgress.Add(methodName);
        var properties = ImmutableArray.CreateBuilder<OptionProperty>();

        foreach (var property in GetProperties(type))
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (Classify(type, property) is { } optionProperty)
            {
                properties.Add(optionProperty);
            }
        }

        _inProgress.Remove(methodName);
        _completed.Add(methodName);
        _types.Add(new OptionBindingType(typeName, methodName, new EquatableArray<OptionProperty>(properties.ToImmutable())));
        return methodName;
    }

    private OptionProperty? Classify(INamedTypeSymbol owner, IPropertySymbol property)
    {
        var setter = property.SetMethod;
        var hasAccessibleSetter = setter is not null && IsAccessible(setter);

        if (hasAccessibleSetter && setter!.IsInitOnly)
        {
            Report(GeneratorDiagnosticKind.InitOnlyOptionProperty, owner, property);
            return null;
        }

        var type = property.Type;

        if (OptionValueClassifier.GetValue(type) is { } value)
        {
            return hasAccessibleSetter
                ? new OptionProperty(property.Name, OptionPropertyKind.Value, value.Kind, value.TypeName,
                    OptionCollectionKind.None, null, true)
                : null;
        }

        if (OptionValueClassifier.GetCollection(type) is { } collection)
        {
            if (!hasAccessibleSetter)
            {
                return null;
            }

            if (OptionValueClassifier.GetValue(collection.ElementType) is not { } element)
            {
                Report(GeneratorDiagnosticKind.UnsupportedOptionProperty, owner, property, TypeNames.FullyQualified(type));
                return null;
            }

            return new OptionProperty(property.Name, OptionPropertyKind.Collection, element.Kind, element.TypeName,
                collection.Kind, null, true);
        }

        if (OptionValueClassifier.IsNestedType(type)
            && type is INamedTypeSymbol nested
            && (!hasAccessibleSetter || OptionValueClassifier.HasPublicParameterlessConstructor(nested)))
        {
            var nestedTypeName = TypeNames.FullyQualified(nested.WithNullableAnnotation(NullableAnnotation.NotAnnotated));
            var nestedMethodName = "Bind" + TypeNames.ToIdentifier(TypeNames.Readable(nestedTypeName));

            if (_inProgress.Contains(nestedMethodName))
            {
                Report(GeneratorDiagnosticKind.CyclicOptionType, owner, property, nestedTypeName);
                return null;
            }

            Collect(nested);
            return new OptionProperty(property.Name, OptionPropertyKind.Nested, OptionValueKind.None, nestedTypeName,
                OptionCollectionKind.None, nestedMethodName, hasAccessibleSetter);
        }

        if (hasAccessibleSetter)
        {
            Report(GeneratorDiagnosticKind.UnsupportedOptionProperty, owner, property, TypeNames.FullyQualified(type));
        }

        return null;
    }

    private void Report(
        GeneratorDiagnosticKind kind,
        INamedTypeSymbol owner,
        IPropertySymbol property,
        string? typeName = null)
    {
        var propertyLocation = property.Locations.FirstOrDefault(static item => item.IsInSource);
        _diagnostics.Add(new GeneratorDiagnostic(
            kind,
            propertyLocation is null ? location : SourceLocation.From(propertyLocation),
            TypeNames.Readable(TypeNames.FullyQualified(owner)),
            property.Name,
            typeName is null ? null : TypeNames.Readable(typeName)));
    }

    private static IEnumerable<IPropertySymbol> GetProperties(INamedTypeSymbol type)
    {
        var seen = new HashSet<string>(StringComparer.Ordinal);

        for (var current = type;
             current is not null && current.SpecialType != SpecialType.System_Object;
             current = current.BaseType)
        {
            foreach (var member in current.GetMembers())
            {
                if (member is IPropertySymbol
                    {
                        IsStatic: false,
                        IsIndexer: false,
                        GetMethod: not null
                    } property
                    && IsAccessible(property.GetMethod)
                    && seen.Add(property.Name))
                {
                    yield return property;
                }
            }
        }
    }

    private static bool IsAccessible(IMethodSymbol method) =>
        method.DeclaredAccessibility is Accessibility.Public or Accessibility.Internal
            or Accessibility.ProtectedOrInternal;
}
