namespace Laneforge.SourceGenerators.ServiceRegistration.Models;

internal readonly record struct ServiceRegistrationCandidate(
    ServiceRegistration Registration,
    SourceLocation Location);
