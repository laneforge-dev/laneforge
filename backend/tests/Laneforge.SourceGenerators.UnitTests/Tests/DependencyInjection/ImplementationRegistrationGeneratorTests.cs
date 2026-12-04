namespace Laneforge.SourceGenerators.UnitTests.Tests.DependencyInjection;

public sealed class ImplementationRegistrationGeneratorTests
{
    private const string EndpointInterface = """
                                             using Laneforge.DependencyInjection;

                                             namespace App;

                                             [RegisterImplementations(RegistrationLifetime.Singleton)]
                                             public interface IEndpoint;

                                             """;

    [Fact]
    public void Generator_Should_RegisterEveryImplementation_When_InterfaceRegistersImplementations()
    {
        var result = GeneratorTestHelper.Run(EndpointInterface + """
                                                                 public sealed class GetHealthEndpoint : IEndpoint;

                                                                 public sealed class GetReposEndpoint : IEndpoint;

                                                                 public sealed class Unrelated;
                                                                 """);

        result.GeneratedSource.Should().Contain(
            "services.AddSingleton<global::App.IEndpoint, global::App.GetHealthEndpoint>();");
        result.GeneratedSource.Should().Contain(
            "services.AddSingleton<global::App.IEndpoint, global::App.GetReposEndpoint>();");
        result.GeneratedSource.Should().NotContain("Unrelated");
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_UseInterfaceLifetime_When_InterfaceIsScoped()
    {
        var result = GeneratorTestHelper.Run("""
                                             using Laneforge.DependencyInjection;

                                             [RegisterImplementations(RegistrationLifetime.Scoped)]
                                             public interface IHandler;

                                             public sealed class Handler : IHandler;
                                             """);

        result.GeneratedSource.Should().Contain("services.AddScoped<global::IHandler, global::Handler>();");
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_RegisterInheritedImplementationOnce_When_ClassIsPartialAndDerived()
    {
        var result = GeneratorTestHelper.Run(EndpointInterface + """
                                                                 public abstract class EndpointBase : IEndpoint;

                                                                 public sealed partial class DerivedEndpoint : EndpointBase;

                                                                 public sealed partial class DerivedEndpoint;
                                                                 """);

        GeneratorAssertions.Count(
                result.GeneratedSource,
                "services.AddSingleton<global::App.IEndpoint, global::App.DerivedEndpoint>();")
            .Should().Be(1);
        result.GeneratedSource.Should().NotContain("EndpointBase");
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_RegisterClosedInterface_When_InterfaceIsGeneric()
    {
        var result = GeneratorTestHelper.Run("""
                                             using Laneforge.DependencyInjection;

                                             [RegisterImplementations(RegistrationLifetime.Transient)]
                                             public interface IConsumer<T>;

                                             public sealed class StringConsumer : IConsumer<string>;
                                             """);

        result.GeneratedSource.Should().Contain(
            "services.AddTransient<global::IConsumer<string>, global::StringConsumer>();");
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_WarnAndEmitOnce_When_ImplementationAlsoHasServiceAttribute()
    {
        var result = GeneratorTestHelper.Run(EndpointInterface + """
                                                                 [SingletonService(typeof(IEndpoint))]
                                                                 public sealed class GetHealthEndpoint : IEndpoint;
                                                                 """);

        result.GeneratorDiagnostics.Should().ContainSingle(static diagnostic => diagnostic.Id == "LFDI003");
        GeneratorAssertions.Count(
                result.GeneratedSource,
                "services.AddSingleton<global::App.IEndpoint, global::App.GetHealthEndpoint>();")
            .Should().Be(1);
    }

    [Fact]
    public void Generator_Should_ReportErrorAndOmitRegistration_When_ImplementationIsGeneric()
    {
        var result = GeneratorTestHelper.Run(EndpointInterface + """
                                                                 public sealed class GenericEndpoint<T> : IEndpoint;
                                                                 """);

        GeneratorAssertions.AssertError(result, "LFDI007");
        result.GeneratedSource.Should().NotContain("GenericEndpoint");
    }
}
