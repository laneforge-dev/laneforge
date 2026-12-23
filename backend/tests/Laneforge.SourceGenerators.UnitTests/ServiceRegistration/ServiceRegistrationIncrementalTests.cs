namespace Laneforge.SourceGenerators.UnitTests.ServiceRegistration;

public sealed class ServiceRegistrationIncrementalTests
{
    private static readonly string[] AllTrackingNames =
    [
        "SingletonServices",
        "ScopedServices",
        "TransientServices",
        "Implementations",
        "RegistrationTarget",
        "ServiceInput"
    ];

    [Fact]
    public void UnrelatedEditIsCached() =>
        IncrementalAssertions.AssertUnrelatedEditIsCached(
            new ServiceRegistrationGenerator(),
            """
            using Laneforge.DependencyInjection;
            [SingletonService] class Singleton;
            [ScopedService] class Scoped;
            [TransientService] class Transient;
            [RegisterImplementations(RegistrationLifetime.Singleton)] interface IHandler;
            class Handler : IHandler;
            """,
            AllTrackingNames);

    [Fact]
    public void AddingAttributeRerunsOnlyAffectedPipelineAndOutput() =>
        IncrementalAssertions.AssertEditRerunsOnly(
            new ServiceRegistrationGenerator(),
            """
            using Laneforge.DependencyInjection;
            [SingletonService] class First;
            [TransientService] class Transient;
            [RegisterImplementations(RegistrationLifetime.Singleton)] interface IHandler;
            class Handler : IHandler;
            class Second;
            """,
            """
            using Laneforge.DependencyInjection;
            [SingletonService] class First;
            [TransientService] class Transient;
            [RegisterImplementations(RegistrationLifetime.Singleton)] interface IHandler;
            class Handler : IHandler;
            [ScopedService] class Second;
            """,
            "Laneforge.DependencyInjection.ServiceCollection.g.cs",
            AllTrackingNames,
            ["ScopedServices", "ServiceInput"]);
}
