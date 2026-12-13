using Laneforge.SourceGenerators.EnumText.Models;

namespace Laneforge.SourceGenerators.EnumText;

internal static class EnumTextModelFactory
{
    internal static EnumTextResult Create(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        var type = (INamedTypeSymbol)context.TargetSymbol;
        var members = ImmutableArray.CreateBuilder<EnumTextMember>();
        var diagnostics = ImmutableArray.CreateBuilder<GeneratorDiagnostic>();
        var texts = new Dictionary<string, string>(StringComparer.Ordinal);

        foreach (var member in type.GetMembers().OfType<IFieldSymbol>().Where(static member => member.HasConstantValue))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var location = SourceLocation.From(member.Locations.FirstOrDefault() ?? Location.None);
            var attribute = member.Find(AttributeNames.Text);
            if (attribute is null)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.EnumMemberWithoutText,
                    location,
                    type.Name,
                    member.Name));
                continue;
            }

            var text = attribute.ConstructorArguments.FirstOrDefault().Value as string ?? string.Empty;
            if (text.Length == 0)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.EnumTextEmpty,
                    location,
                    type.Name,
                    member.Name));
                continue;
            }

            if (!IsKebabCase(text))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.EnumTextNotKebabCase,
                    location,
                    text,
                    type.Name,
                    member.Name));
                continue;
            }

            if (texts.TryGetValue(text, out var existing))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.EnumTextDuplicate,
                    location,
                    text,
                    existing,
                    member.Name));
                continue;
            }

            texts.Add(text, member.Name);
            members.Add(new EnumTextMember(member.Name, text));
        }

        EnumTextModel? model = diagnostics.Any(static diagnostic =>
            GeneratorDiagnostics.GetDescriptor(diagnostic.Kind).DefaultSeverity == DiagnosticSeverity.Error)
            ? null
            : new EnumTextModel(
                type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString(),
                type.Name,
                TypeNames.FullyQualified(type),
                type.DeclaredAccessibility == Accessibility.Public ? "public" : "internal",
                type.ToDisplayString(),
                new EquatableArray<EnumTextMember>(members.ToImmutable()));
        return new EnumTextResult(
            model,
            new EquatableArray<GeneratorDiagnostic>(diagnostics.ToImmutable()));
    }

    internal static GeneratorDiagnostic? ValidateTextMember(
        GeneratorAttributeSyntaxContext context,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var member = (IFieldSymbol)context.TargetSymbol;
        var type = member.ContainingType;
        if (type.Has(AttributeNames.EnumText))
        {
            return null;
        }

        return new GeneratorDiagnostic(
            GeneratorDiagnosticKind.TextOnNonEnumTextMember,
            SourceLocation.From(member.Locations.FirstOrDefault() ?? Location.None),
            type.Name,
            member.Name);
    }

    private static bool IsKebabCase(string value)
    {
        var segmentStart = true;
        foreach (var character in value)
        {
            if (character == '-')
            {
                if (segmentStart)
                {
                    return false;
                }

                segmentStart = true;
                continue;
            }

            if (character is not (>= 'a' and <= 'z') and not (>= '0' and <= '9'))
            {
                return false;
            }

            segmentStart = false;
        }

        return !segmentStart;
    }
}
