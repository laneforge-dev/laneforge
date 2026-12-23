namespace Laneforge.SourceGenerators.UnitTests.ServiceRegistration;

public sealed class ServiceRegistrationRuntimeTests
{
    [Fact]
    public void ResolvesGeneratedRegistrations()
    {
        const string source = """
                              using Laneforge.DependencyInjection;
                              using Microsoft.Extensions.DependencyInjection;

                              public interface IService;

                              [SingletonService(typeof(IService), asSelf: true)]
                              public sealed class Service : IService;

                              [RegisterImplementations(RegistrationLifetime.Transient)]
                              public interface IHandler;
                              public sealed class Handler : IHandler;

                              public static class Probe
                              {
                                  public static bool Run()
                                  {
                                      var services = new ServiceCollection();
                                      services.AddRuntimeServices();
                                      using var provider = services.BuildServiceProvider();
                                      return ReferenceEquals(provider.GetRequiredService<IService>(), provider.GetRequiredService<Service>())
                                          && provider.GetRequiredService<IHandler>() is Handler;
                                  }
                              }
                              """;

        var run = GeneratorRun.Execute(
            new ServiceRegistrationGenerator(),
            source,
            assemblyName: $"ServiceRuntime{Guid.NewGuid():N}",
            rootNamespace: "Runtime");
        run.Invoke("Probe", "Run").Should().Be(true);
    }
}
