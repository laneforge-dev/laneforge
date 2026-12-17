using Laneforge.SourceGenerators.EnumMap.Models;

namespace Laneforge.SourceGenerators.EnumMap;

internal static class EnumMapModelFactory
{
    internal static EnumMapSet Create(GeneratorAttributeSyntaxContext context, CancellationToken cancellationToken)
    {
        var type = (INamedTypeSymbol)context.TargetSymbol;
        var maps = ImmutableArray.CreateBuilder<EnumMapModel>();
        var diagnostics = ImmutableArray.CreateBuilder<GeneratorDiagnostic>();
        foreach (var attribute in context.Attributes)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (attribute.AttributeClass is not { TypeArguments: { Length: 2 } arguments }
                || arguments[0] is not INamedTypeSymbol { TypeKind: TypeKind.Enum } source
                || arguments[1] is not INamedTypeSymbol { TypeKind: TypeKind.Enum } target)
            {
                continue;
            }

            var fallback = attribute.ConstructorArguments.Length == 1 && attribute.ConstructorArguments[0].Value is { } value
                ? Members(target).FirstOrDefault(member => Equals(member.ConstantValue, value))?.Name
                : null;
            var names = new HashSet<string>(Members(target).Select(static member => member.Name), StringComparer.Ordinal);
            var members = ImmutableArray.CreateBuilder<string>();
            foreach (var member in Members(source))
            {
                if (names.Contains(member.Name))
                {
                    members.Add(member.Name);
                }
                else if (fallback is null)
                {
                    var location = attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation();
                    diagnostics.Add(new GeneratorDiagnostic(
                        GeneratorDiagnosticKind.EnumMapMemberMissing,
                        SourceLocation.From(location ?? Location.None),
                        source.Name,
                        member.Name,
                        target.Name));
                }
            }

            maps.Add(new EnumMapModel(
                TypeNames.FullyQualified(source),
                TypeNames.FullyQualified(target),
                fallback,
                new EquatableArray<string>(members.ToImmutable())));
        }

        return new EnumMapSet(
            type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString(),
            type.Name,
            type.ToDisplayString(),
            new EquatableArray<EnumMapModel>(maps.ToImmutable()),
            new EquatableArray<GeneratorDiagnostic>(diagnostics.ToImmutable()));
    }

    private static IEnumerable<IFieldSymbol> Members(INamedTypeSymbol type) =>
        type.GetMembers().OfType<IFieldSymbol>().Where(static member => member.HasConstantValue);
}
