using Laneforge.SourceGenerators.Generators.Options.Models;

namespace Laneforge.SourceGenerators.Generators.Options;

internal static class OptionCandidateFactory
{
    internal static OptionCandidate Create(
        GeneratorAttributeSyntaxContext attributeContext,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var type = (INamedTypeSymbol)attributeContext.TargetSymbol;
        var attribute = attributeContext.Attributes[0];
        var configuredName = attribute.ConstructorArguments.Length > 0
            ? attribute.ConstructorArguments[0].Value as string
            : null;
        var sectionName = configuredName is null || configuredName.Trim().Length == 0 ? type.Name : configuredName;
        var location = SourceLocation.From(
            attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation()
            ?? type.Locations.FirstOrDefault()
            ?? Location.None);

        if (type.IsAbstract || type.IsStatic || type.IsGenericType
            || !OptionValueClassifier.HasPublicParameterlessConstructor(type))
        {
            return new OptionCandidate(
                null,
                default,
                new EquatableArray<GeneratorDiagnostic>([
                    new GeneratorDiagnostic(
                        GeneratorDiagnosticKind.InvalidOptionType,
                        location,
                        TypeNames.Readable(TypeNames.FullyQualified(type)))
                ]));
        }

        var collector = new OptionTypeCollector(location, cancellationToken);
        var methodName = collector.Collect(type);

        return new OptionCandidate(
            new OptionRegistration(TypeNames.FullyQualified(type), sectionName, methodName),
            collector.Types,
            collector.Diagnostics);
    }
}
