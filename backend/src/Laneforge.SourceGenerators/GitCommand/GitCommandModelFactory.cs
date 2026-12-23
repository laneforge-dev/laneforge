using Laneforge.SourceGenerators.GitCommand.Models;

namespace Laneforge.SourceGenerators.GitCommand;

internal static class GitCommandModelFactory
{
    internal static CommandSetResult Create(
        GeneratorAttributeSyntaxContext context,
        CommandSetKind kind,
        CancellationToken cancellationToken)
    {
        var type = (INamedTypeSymbol)context.TargetSymbol;
        var diagnostics = ImmutableArray.CreateBuilder<GeneratorDiagnostic>();
        var members = ImmutableArray.CreateBuilder<CommandMember>();
        var memberAttribute = kind == CommandSetKind.Git ? AttributeNames.GitCommand : AttributeNames.GhCommand;
        INamedTypeSymbol? entryType = null;

        if (kind == CommandSetKind.Git)
        {
            entryType = context.Attributes[0].ConstructorArguments.FirstOrDefault().Value as INamedTypeSymbol;
            if (entryType is null || !HasCommandProperty(entryType, type))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.CommandEntryWithoutCommandProperty,
                    SourceLocation.From(type.Locations.FirstOrDefault() ?? Location.None),
                    entryType is null ? "<unknown>" : TypeNames.Readable(TypeNames.FullyQualified(entryType)),
                    TypeNames.Readable(TypeNames.FullyQualified(type))));
            }
        }

        foreach (var member in type.GetMembers().OfType<IFieldSymbol>().Where(static member => member.HasConstantValue))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var location = SourceLocation.From(member.Locations.FirstOrDefault() ?? Location.None);
            var attribute = member.Find(memberAttribute);
            if (attribute is null)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.CommandMemberWithoutAttribute,
                    location,
                    type.Name,
                    member.Name));
                continue;
            }

            var words = attribute.ConstructorArguments.FirstOrDefault().Value as string ?? string.Empty;
            if (string.IsNullOrWhiteSpace(words))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.CommandWordsEmpty,
                    location,
                    type.Name,
                    member.Name));
                continue;
            }

            var undo = attribute.ConstructorArguments.Length > 1
                ? (CommandUndo)(attribute.ConstructorArguments[1].Value as int? ?? 0)
                : CommandUndo.Supported;
            var finalize = attribute.ConstructorArguments.Length > 2
                ? (CommandFinalize)(attribute.ConstructorArguments[2].Value as int? ?? 0)
                : CommandFinalize.NotNeeded;
            if (kind == CommandSetKind.Gh && undo == CommandUndo.Supported)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.GhCommandUndoSupported,
                    location,
                    type.Name,
                    member.Name));
                continue;
            }

            if (finalize == CommandFinalize.Required && undo != CommandUndo.Supported)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.FinalizeWithoutUndo,
                    location,
                    type.Name,
                    member.Name));
                continue;
            }

            var text = ToKebabCase(member.Name);
            if (!IsKebabCase(text))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.CommandTextNotKebabCase,
                    location,
                    type.Name,
                    member.Name,
                    text));
                continue;
            }

            members.Add(new CommandMember(member.Name, words, text, undo, finalize));
        }

        CommandSetModel? model = diagnostics.Count > 0
            ? null
            : new CommandSetModel(
                kind,
                type.ContainingNamespace.IsGlobalNamespace ? string.Empty : type.ContainingNamespace.ToDisplayString(),
                type.Name,
                TypeNames.FullyQualified(type),
                type.DeclaredAccessibility == Accessibility.Public ? "public" : "internal",
                type.ToDisplayString(),
                entryType is null ? null : TypeNames.FullyQualified(entryType),
                new EquatableArray<CommandMember>(members.ToImmutable()));
        return new CommandSetResult(
            model,
            new EquatableArray<GeneratorDiagnostic>(diagnostics.ToImmutable()));
    }

    private static bool HasCommandProperty(INamedTypeSymbol entryType, INamedTypeSymbol commandType) =>
        entryType.GetMembers("Command")
            .OfType<IPropertySymbol>()
            .Any(property => SymbolEqualityComparer.Default.Equals(property.Type, commandType));

    private static string ToKebabCase(string value)
    {
        var builder = new StringBuilder(value.Length + 4);
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (index > 0 && char.IsUpper(character)
                && (char.IsLower(value[index - 1]) || char.IsDigit(value[index - 1])))
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(character));
        }

        return builder.ToString();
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
