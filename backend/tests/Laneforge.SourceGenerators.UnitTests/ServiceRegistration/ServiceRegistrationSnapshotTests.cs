using VerifyXunit;

namespace Laneforge.SourceGenerators.UnitTests.ServiceRegistration;

public sealed class ServiceRegistrationSnapshotTests
{
    [Fact]
    public Task EmitsAllRegistrationShapes()
    {
        const string source = """
                              using System.Runtime.Versioning;
                              using Laneforge.DependencyInjection;

                              public interface IService;
                              public interface IRepository<T>;

                              [SingletonService]
                              public sealed class Singleton;

                              [ScopedService(typeof(IService), asSelf: true)]
                              public sealed class Scoped : IService;

                              [TransientService]
                              public sealed class Transient;

                              [ScopedService(typeof(IRepository<>))]
                              public sealed class Repository<T> : IRepository<T>;

                              [RegisterImplementations(RegistrationLifetime.Transient)]
                              public interface IHandler;
                              public sealed class Handler : IHandler;

                              [SupportedOSPlatform("windows")]
                              [SingletonService]
                              public sealed class WindowsOnly;
                              """;

        var run = GeneratorRun.Execute(
            new ServiceRegistrationGenerator(),
            source,
            assemblyName: "laneforge-cli",
            rootNamespace: "Laneforge.Cli");
        run.ShouldCompile();
        return Verifier.Verify(run.Driver);
    }
}
