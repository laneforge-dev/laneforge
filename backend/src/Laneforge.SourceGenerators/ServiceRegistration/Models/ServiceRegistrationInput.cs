namespace Laneforge.SourceGenerators.ServiceRegistration.Models;

internal readonly record struct ServiceRegistrationInput(
    EquatableArray<ServiceCandidate> Candidates,
    RegistrationTarget Target);
