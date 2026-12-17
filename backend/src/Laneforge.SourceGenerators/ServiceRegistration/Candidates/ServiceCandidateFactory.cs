using Laneforge.SourceGenerators.ServiceRegistration.Models;
using ServiceRegistrationModel = Laneforge.SourceGenerators.ServiceRegistration.Models.ServiceRegistration;

namespace Laneforge.SourceGenerators.ServiceRegistration.Candidates;

internal static class ServiceCandidateFactory
{
    internal static ServiceCandidate Create(
        GeneratorAttributeSyntaxContext attributeContext,
        ServiceRegistrationLifetime lifetime,
        CancellationToken cancellationToken)
    {
        var implementationType = (INamedTypeSymbol)attributeContext.TargetSymbol;
        var implementationTypeName = TypeNames.GetRegistrationTypeName(implementationType);
        var platformCondition = PlatformConditionFactory.Create(implementationType);
        var registrations = ImmutableArray.CreateBuilder<ServiceRegistrationCandidate>();
        var diagnostics = ImmutableArray.CreateBuilder<GeneratorDiagnostic>();

        foreach (var attribute in attributeContext.Attributes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var location = SourceLocation.From(
                attribute.ApplicationSyntaxReference?.GetSyntax(cancellationToken).GetLocation()
                ?? implementationType.Locations.FirstOrDefault()
                ?? Location.None);

            if (implementationType.IsAbstract)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.AbstractImplementation,
                    location,
                    implementationTypeName));
                continue;
            }

            var serviceType = attribute.ConstructorArguments.Length > 0
                ? attribute.ConstructorArguments[0].Value as INamedTypeSymbol
                : null;
            var asSelf = attribute.ConstructorArguments.Length > 1
                         && attribute.ConstructorArguments[1].Value is true;

            if (asSelf && serviceType is null)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.RedundantAsSelf,
                    location,
                    implementationTypeName));
                continue;
            }

            if (serviceType is not null && !TypeNames.IsCompatibleServiceType(implementationType, serviceType))
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.IncompatibleServiceType,
                    location,
                    TypeNames.GetRegistrationTypeName(serviceType),
                    implementationTypeName));
                continue;
            }

            var serviceTypeName = serviceType is null
                ? implementationTypeName
                : TypeNames.GetRegistrationTypeName(serviceType);
            var isOpenGeneric = implementationType.IsGenericType;

            if (serviceType is not null
                && isOpenGeneric
                && implementationType.Arity != serviceType.Arity)
            {
                diagnostics.Add(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.GenericArityMismatch,
                    location,
                    serviceTypeName,
                    implementationTypeName));
                continue;
            }

            registrations.Add(new ServiceRegistrationCandidate(
                new ServiceRegistrationModel(
                    implementationTypeName,
                    serviceTypeName,
                    lifetime,
                    isOpenGeneric,
                    asSelf && !isOpenGeneric,
                    platformCondition),
                location));

            if (asSelf)
            {
                registrations.Add(new ServiceRegistrationCandidate(
                    new ServiceRegistrationModel(
                        implementationTypeName,
                        implementationTypeName,
                        lifetime,
                        isOpenGeneric,
                        PlatformCondition: platformCondition),
                    location));
            }
        }

        return new ServiceCandidate(
            new EquatableArray<ServiceRegistrationCandidate>(registrations.ToImmutable()),
            new EquatableArray<GeneratorDiagnostic>(diagnostics.ToImmutable()));
    }
}
