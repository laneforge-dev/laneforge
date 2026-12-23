namespace Laneforge.SourceGenerators.UnitTests.ServiceRegistration;

public sealed class ServiceRegistrationDiagnosticTests
{
    public static TheoryData<string, string> Cases => new()
    {
        { "LFDI001", "[SingletonService] abstract class Service;" },
        { "LFDI002", "interface IService; [ScopedService(typeof(IService))] class Service;" },
        { "LFDI003", "[TransientService, TransientService] class Service;" },
        { "LFDI004", "[SingletonService, ScopedService] class Service;" },
        { "LFDI005", "[SingletonService(asSelf: true)] class Service;" },
        { "LFDI006", "interface IService<T>; [ScopedService(typeof(IService<>))] class Service<T1, T2> : IService<T1>;" },
        { "LFDI007", "[RegisterImplementations(RegistrationLifetime.Singleton)] interface IService; class Service<T> : IService;" }
    };

    [Theory]
    [MemberData(nameof(Cases))]
    public void ReportsExpectedDiagnostic(string diagnosticId, string declarations)
    {
        var run = GeneratorRun.Execute(
            new ServiceRegistrationGenerator(),
            $$"""
              using Laneforge.DependencyInjection;
              {{declarations}}
              """);

        run.ShouldHaveDiagnostic(diagnosticId);
        run.GeneratorDiagnostics.Single(diagnostic => diagnostic.Id == diagnosticId)
            .Location.GetLineSpan().Path.Should().EndWith("TestSource.cs");
    }
}
