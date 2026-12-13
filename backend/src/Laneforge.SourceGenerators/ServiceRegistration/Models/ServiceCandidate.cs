namespace Laneforge.SourceGenerators.ServiceRegistration.Models;

internal readonly record struct ServiceCandidate(
    EquatableArray<ServiceRegistrationCandidate> Registrations,
    EquatableArray<GeneratorDiagnostic> Diagnostics)
{
    internal bool IsEmpty => Registrations.IsEmpty && Diagnostics.IsEmpty;
}
