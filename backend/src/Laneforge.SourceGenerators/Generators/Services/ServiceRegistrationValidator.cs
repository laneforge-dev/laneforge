using Laneforge.SourceGenerators.Generators.Services.Models;

namespace Laneforge.SourceGenerators.Generators.Services;

internal static class ServiceRegistrationValidator
{
    internal static ImmutableArray<ServiceRegistration> ValidateDuplicates(
        ImmutableArray<ServiceRegistrationCandidate> candidates,
        SourceProductionContext output)
    {
        var cancellationToken = output.CancellationToken;
        var validRegistrations = ImmutableArray.CreateBuilder<ServiceRegistration>();

        foreach (var serviceGroup in candidates
                     .OrderBy(static candidate => candidate.Registration.ImplementationTypeName, StringComparer.Ordinal)
                     .ThenBy(static candidate => candidate.Registration.ServiceTypeName, StringComparer.Ordinal)
                     .ThenBy(static candidate => candidate.Location.Path, StringComparer.Ordinal)
                     .ThenBy(static candidate => candidate.Location.SpanStart)
                     .GroupBy(static candidate => (
                         candidate.Registration.ImplementationTypeName,
                         candidate.Registration.ServiceTypeName)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var registrations = serviceGroup.ToImmutableArray();
            var lifetimes = registrations
                .Select(static candidate => candidate.Registration.Lifetime)
                .Distinct()
                .OrderBy(static lifetime => lifetime)
                .ToImmutableArray();

            if (lifetimes.Length > 1)
            {
                var conflict = registrations.First(candidate =>
                    candidate.Registration.Lifetime != registrations[0].Registration.Lifetime);
                output.ReportDiagnostic(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.ConflictingLifetimes,
                    conflict.Location,
                    conflict.Registration.ServiceTypeName,
                    conflict.Registration.ImplementationTypeName,
                    lifetimes[0].ToString(),
                    lifetimes[1].ToString()).ToDiagnostic());
                continue;
            }

            validRegistrations.Add(registrations[0].Registration);

            foreach (var duplicate in registrations.Skip(1))
            {
                cancellationToken.ThrowIfCancellationRequested();
                output.ReportDiagnostic(new GeneratorDiagnostic(
                    GeneratorDiagnosticKind.DuplicateRegistration,
                    duplicate.Location,
                    duplicate.Registration.ServiceTypeName,
                    duplicate.Registration.ImplementationTypeName,
                    duplicate.Registration.Lifetime.ToString()).ToDiagnostic());
            }
        }

        return validRegistrations.ToImmutable();
    }
}
