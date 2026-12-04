using Laneforge.SourceGenerators.Generators.Services.Enums;

namespace Laneforge.SourceGenerators.Generators.Services.Models;

internal readonly record struct ServiceRegistration(
    string ImplementationTypeName,
    string ServiceTypeName,
    ServiceRegistrationLifetime Lifetime,
    bool IsOpenGeneric,
    bool ResolvesImplementation = false,
    string? PlatformCondition = null);
