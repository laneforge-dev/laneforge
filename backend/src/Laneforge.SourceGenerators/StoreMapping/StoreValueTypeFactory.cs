using Laneforge.SourceGenerators.StoreMapping.Models;

namespace Laneforge.SourceGenerators.StoreMapping;

internal static class StoreValueTypeFactory
{
    internal static StoreValueType? Create(ITypeSymbol propertyType)
    {
        var type = propertyType;
        if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable)
        {
            type = nullable.TypeArguments[0];
        }

        if (IsPlain(type))
        {
            return new StoreValueType(TypeNames.FullyQualified(type), StoreValueKind.Plain, string.Empty, string.Empty);
        }

        if (type.TypeKind == TypeKind.Enum)
        {
            if (!type.Has(AttributeNames.EnumText)
                && !type.Has(AttributeNames.GitCommands)
                && !type.Has(AttributeNames.GhCommands))
            {
                return null;
            }

            return new StoreValueType(
                TypeNames.FullyQualified(type),
                StoreValueKind.EnumText,
                type.Name + "StoreConverter",
                TypeNames.FullyQualified(type.ContainingNamespace.GetTypeMembers(type.Name + "Text").FirstOrDefault()
                    ?? type) + (type.ContainingNamespace.GetTypeMembers(type.Name + "Text").Any() ? string.Empty : "Text"));
        }

        if (type.Has(AttributeNames.TextValue))
        {
            return new StoreValueType(
                TypeNames.FullyQualified(type),
                StoreValueKind.TextValue,
                type.Name + "StoreConverter",
                string.Empty);
        }

        return null;
    }

    internal static bool IsSupported(ITypeSymbol propertyType, StoreValueType? value) =>
        value is not null;

    private static bool IsPlain(ITypeSymbol type) =>
        type.SpecialType is SpecialType.System_String
            or SpecialType.System_Boolean
            or SpecialType.System_Int32
            or SpecialType.System_Int64
            or SpecialType.System_Double
        || type.ToDisplayString() is "System.Guid" or "System.DateTimeOffset"
        || type is IArrayTypeSymbol { ElementType.SpecialType: SpecialType.System_Byte };
}
