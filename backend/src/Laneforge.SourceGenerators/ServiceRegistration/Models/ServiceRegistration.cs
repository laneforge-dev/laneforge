namespace Laneforge.SourceGenerators.ServiceRegistration.Models;

internal readonly record struct ServiceRegistration(
    string ImplementationTypeName,
    string ServiceTypeName,
    ServiceRegistrationLifetime Lifetime,
    bool IsOpenGeneric,
    bool ResolvesImplementation = false,
    string? PlatformCondition = null);
