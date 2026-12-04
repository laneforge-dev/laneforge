using Laneforge.SourceGenerators.Generators.Options.Enums;
using Laneforge.SourceGenerators.Generators.Options.Models;

namespace Laneforge.SourceGenerators.Generators.Options;

internal static class OptionValueClassifier
{
    private static readonly string[] ListTypeNames =
    [
        "System.Collections.Generic.List<T>",
        "System.Collections.Generic.IList<T>",
        "System.Collections.Generic.ICollection<T>",
        "System.Collections.Generic.IEnumerable<T>",
        "System.Collections.Generic.IReadOnlyList<T>",
        "System.Collections.Generic.IReadOnlyCollection<T>"
    ];

    internal static OptionValue? GetValue(ITypeSymbol type)
    {
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            var underlying = nullable.TypeArguments[0];
            return underlying.IsValueType ? GetNonNullableValue(underlying) : null;
        }

        return GetNonNullableValue(type);
    }

    internal static (ITypeSymbol ElementType, OptionCollectionKind Kind)? GetCollection(ITypeSymbol type)
    {
        if (type is IArrayTypeSymbol { Rank: 1 } array)
        {
            return (array.ElementType, OptionCollectionKind.Array);
        }

        if (type is INamedTypeSymbol { IsGenericType: true, TypeArguments.Length: 1 } named
            && ListTypeNames.Contains(named.OriginalDefinition.ToDisplayString(), StringComparer.Ordinal))
        {
            return (named.TypeArguments[0], OptionCollectionKind.List);
        }

        return null;
    }

    internal static bool IsNestedType(ITypeSymbol type) =>
        type is INamedTypeSymbol
        {
            TypeKind: TypeKind.Class,
            IsAbstract: false,
            IsStatic: false,
            IsGenericType: false,
            SpecialType: SpecialType.None
        } named
        && !IsSystemType(named)
        && !named.AllInterfaces.Any(static interfaceType =>
            interfaceType.ToDisplayString() == "System.Collections.IEnumerable");

    internal static bool HasPublicParameterlessConstructor(INamedTypeSymbol type) =>
        type.InstanceConstructors.Any(static constructor =>
            constructor.Parameters.IsEmpty && constructor.DeclaredAccessibility == Accessibility.Public);

    private static OptionValue? GetNonNullableValue(ITypeSymbol type)
    {
        var typeName = TypeNames.FullyQualified(type.WithNullableAnnotation(NullableAnnotation.NotAnnotated));

        var kind = type.SpecialType switch
        {
            SpecialType.System_String => OptionValueKind.String,
            SpecialType.System_Boolean => OptionValueKind.Boolean,
            SpecialType.System_SByte or SpecialType.System_Byte
                or SpecialType.System_Int16 or SpecialType.System_UInt16
                or SpecialType.System_Int32 or SpecialType.System_UInt32
                or SpecialType.System_Int64 or SpecialType.System_UInt64 => OptionValueKind.Integer,
            SpecialType.System_Single or SpecialType.System_Double => OptionValueKind.Floating,
            SpecialType.System_Decimal => OptionValueKind.Decimal,
            _ => OptionValueKind.None
        };

        if (kind == OptionValueKind.None)
        {
            kind = type.TypeKind == TypeKind.Enum
                ? OptionValueKind.Enum
                : type.ToDisplayString() switch
                {
                    "System.Guid" => OptionValueKind.Guid,
                    "System.TimeSpan" => OptionValueKind.TimeSpan,
                    "System.Uri" or "System.Uri?" => OptionValueKind.Uri,
                    _ => OptionValueKind.None
                };
        }

        return kind == OptionValueKind.None ? null : new OptionValue(kind, typeName);
    }

    private static bool IsSystemType(INamedTypeSymbol type)
    {
        var namespaceName = type.ContainingNamespace?.ToDisplayString() ?? string.Empty;
        return namespaceName == "System" || namespaceName.StartsWith("System.", StringComparison.Ordinal)
               || namespaceName == "Microsoft" || namespaceName.StartsWith("Microsoft.", StringComparison.Ordinal);
    }
}
