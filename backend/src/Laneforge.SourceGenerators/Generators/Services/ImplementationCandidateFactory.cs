using Laneforge.SourceGenerators.Generators.Services.Enums;
using Laneforge.SourceGenerators.Generators.Services.Models;

namespace Laneforge.SourceGenerators.Generators.Services;

internal static class ImplementationCandidateFactory
{
    private const string RegisterImplementationsAttributeName =
        "Laneforge.DependencyInjection.RegisterImplementationsAttribute";

    internal static ServiceCandidate Create(GeneratorSyntaxContext context, CancellationToken cancellationToken)
    {
        var declaration = (ClassDeclarationSyntax)context.Node;

        if (context.SemanticModel.GetDeclaredSymbol(declaration, cancellationToken) is not { } implementationType
            || implementationType.IsAbstract
            || !IsFirstDeclaration(implementationType, declaration))
        {
            return default;
        }

        var implementationTypeName = TypeNames.GetRegistrationTypeName(implementationType);
        var platformCondition = PlatformConditionFactory.Create(implementationType);
        var location = SourceLocation.From(declaration.Identifier.GetLocation());
        var registrations = ImmutableArray.CreateBuilder<ServiceRegistrationCandidate>();
        var diagnostics = ImmutableArray.CreateBuilder<GeneratorDiagnostic>();

        foreach (var interfaceType in implementationType.AllInterfaces)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (GetLifetime(interfaceType.OriginalDefinition) is not { } lifetime)
            {
                continue;
            }

            var serviceTypeName = TypeNames.GetRegistrationTypeName(interfaceType);

            if (implementationType.IsGenericType)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.GenericImplementation,
                    location,
                    implementationTypeName,
                    serviceTypeName));
                continue;
            }

            registrations.Add(new ServiceRegistrationCandidate(
                new ServiceRegistration(implementationTypeName, serviceTypeName, lifetime, false, PlatformCondition: platformCondition),
                location));
        }

        return new ServiceCandidate(
            new EquatableArray<ServiceRegistrationCandidate>(registrations.ToImmutable()),
            new EquatableArray<GeneratorDiagnostic>(diagnostics.ToImmutable()));
    }

    private static ServiceRegistrationLifetime? GetLifetime(INamedTypeSymbol interfaceType)
    {
        foreach (var attribute in interfaceType.GetAttributes())
        {
            if (attribute.AttributeClass?.ToDisplayString() == RegisterImplementationsAttributeName
                && attribute.ConstructorArguments.Length == 1
                && attribute.ConstructorArguments[0].Value is int lifetime)
            {
                return (ServiceRegistrationLifetime)lifetime;
            }
        }

        return null;
    }

    private static bool IsFirstDeclaration(INamedTypeSymbol type, ClassDeclarationSyntax declaration)
    {
        var references = type.DeclaringSyntaxReferences;
        return references.Length > 0
               && references[0].SyntaxTree == declaration.SyntaxTree
               && references[0].Span == declaration.Span;
    }
}
