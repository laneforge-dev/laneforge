namespace Laneforge.SourceGenerators.UnitTests.Tests.DependencyInjection;

public sealed class PlatformRegistrationGeneratorTests
{
    [Fact]
    public void Generator_Should_GuardRegistrations_When_ImplementationsDeclarePlatforms()
    {
        const string source = """
                              using System.Runtime.Versioning;
                              using Laneforge.DependencyInjection;

                              public interface IPathRules;

                              [SingletonService(typeof(IPathRules))]
                              [SupportedOSPlatform("windows")]
                              public sealed class WindowsPathRules : IPathRules;

                              [SingletonService(typeof(IPathRules))]
                              [UnsupportedOSPlatform("windows")]
                              public sealed class UnixPathRules : IPathRules;
                              """;

        var result = GeneratorTestHelper.Run(source);

        result.GeneratedSource.Should().Contain(
            """
                    if (global::System.OperatingSystem.IsWindows())
                    {
                        services.AddSingleton<global::IPathRules, global::WindowsPathRules>();
                    }
            """);
        result.GeneratedSource.Should().Contain(
            """
                    if (!global::System.OperatingSystem.IsWindows())
                    {
                        services.AddSingleton<global::IPathRules, global::UnixPathRules>();
                    }
            """);
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_CombineSupportedPlatformsWithOr_When_SeveralAreDeclared()
    {
        const string source = """
                              using System.Runtime.Versioning;
                              using Laneforge.DependencyInjection;

                              public interface IOpener;

                              [SingletonService(typeof(IOpener))]
                              [SupportedOSPlatform("macos12.0")]
                              [SupportedOSPlatform("linux")]
                              public sealed class UnixOpener : IOpener;
                              """;

        var result = GeneratorTestHelper.Run(source);

        result.GeneratedSource.Should().Contain(
            "if ((global::System.OperatingSystem.IsLinux() || global::System.OperatingSystem.IsMacOS()))");
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_GuardImplementationRegistrations_When_InterfaceRegistersImplementations()
    {
        const string source = """
                              using System.Runtime.Versioning;
                              using Laneforge.DependencyInjection;

                              [RegisterImplementations(RegistrationLifetime.Singleton)]
                              public interface IRule;

                              [SupportedOSPlatform("windows")]
                              public sealed class WindowsRule : IRule;

                              public sealed class CommonRule : IRule;
                              """;

        var result = GeneratorTestHelper.Run(source);

        result.GeneratedSource.Should().Contain(
            """
                    if (global::System.OperatingSystem.IsWindows())
                    {
                        services.AddSingleton<global::IRule, global::WindowsRule>();
                    }
            """);
        result.GeneratedSource.Should().Contain("        services.AddSingleton<global::IRule, global::CommonRule>();");
        GeneratorAssertions.AssertNoErrors(result);
    }
}
