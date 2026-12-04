namespace Laneforge.SourceGenerators.Common.Symbols;

internal static class TypeNames
{
    internal static string FullyQualified(ITypeSymbol type) =>
        type.ToDisplayString(SymbolDisplayFormat.FullyQualifiedFormat);

    internal static string Readable(string fullyQualifiedName) =>
        fullyQualifiedName.Replace("global::", string.Empty);

    internal static string GetRegistrationTypeName(INamedTypeSymbol type)
    {
        var registrationType = IsOpenGenericType(type)
            ? type.OriginalDefinition.ConstructUnboundGenericType()
            : type;
        return FullyQualified(registrationType);
    }

    internal static bool IsCompatibleServiceType(INamedTypeSymbol implementationType, INamedTypeSymbol serviceType)
    {
        if (MatchesServiceType(implementationType, serviceType))
        {
            return true;
        }

        for (var baseType = implementationType.BaseType; baseType is not null; baseType = baseType.BaseType)
        {
            if (MatchesServiceType(baseType, serviceType))
            {
                return true;
            }
        }

        return implementationType.AllInterfaces.Any(interfaceType =>
            MatchesServiceType(interfaceType, serviceType));
    }

    internal static bool IsOpenGenericType(INamedTypeSymbol type) =>
        type.IsUnboundGenericType
        || type.TypeArguments.Any(static argument => argument.TypeKind == TypeKind.TypeParameter);

    internal static string ToIdentifier(string value)
    {
        var builder = new StringBuilder(value.Length);

        foreach (var character in value)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
            }
        }

        if (builder.Length == 0)
        {
            return "Assembly";
        }

        if (char.IsDigit(builder[0]))
        {
            builder.Insert(0, '_');
        }

        return builder.ToString();
    }

    private static bool MatchesServiceType(INamedTypeSymbol candidate, INamedTypeSymbol serviceType) =>
        IsOpenGenericType(serviceType)
            ? SymbolEqualityComparer.Default.Equals(
                candidate.OriginalDefinition,
                serviceType.OriginalDefinition)
            : SymbolEqualityComparer.Default.Equals(candidate, serviceType);
}
