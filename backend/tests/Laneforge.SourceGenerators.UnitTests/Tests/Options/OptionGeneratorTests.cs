namespace Laneforge.SourceGenerators.UnitTests.Tests.Options;

public sealed class OptionGeneratorTests
{
    [Fact]
    public void Generator_Should_BindSectionNamedAfterClass_When_NoNameIsGiven()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class MailOptions;
                                             """);

        result.GeneratedSource.Should().Contain("services.AddOptions<global::App.MailOptions>()");
        result.GeneratedSource.Should().Contain("BindAppMailOptions(options, configuration.GetSection(\"MailOptions\"))");
        result.GeneratedSource.Should().Contain(".ValidateOnStart();");
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_UseConfiguredSectionName_When_NameIsGiven()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             [Laneforge.DependencyInjection.Option("Mail")]
                                             public sealed class MailOptions;
                                             """);

        result.GeneratedSource.Should().Contain("configuration.GetSection(\"Mail\")");
        result.GeneratedSource.Should().NotContain("configuration.GetSection(\"MailOptions\")");
    }

    [Fact]
    public void Generator_Should_RegisterEveryOptionInStableOrder_When_SeveralOptionsExist()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class ZetaOptions;

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class AlphaOptions;
                                             """);

        result.GeneratedSource.IndexOf("AddOptions<global::App.AlphaOptions>", StringComparison.Ordinal)
            .Should().BeLessThan(result.GeneratedSource.IndexOf("AddOptions<global::App.ZetaOptions>", StringComparison.Ordinal));
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_EmitEmptyRegistration_When_NoOptionsExist()
    {
        var result = GeneratorTestHelper.Run("namespace App; public sealed class Plain;");

        result.GeneratedSource.Should().Contain("AddGeneratorTestsServices(");
        result.GeneratedSource.Should().NotContain("AddOptions");
        result.GeneratedSource.Should().NotContain("InvalidValue");
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_NotUseReflectionBinder_When_OptionsAreGenerated()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class HostOptions
                                             {
                                                 public string Version { get; set; } = "dev";
                                             }
                                             """);

        result.GeneratedSource.Should().NotContain("BindConfiguration");
        result.GeneratedSource.Should().NotContain(".Bind(");
        result.GeneratedSource.Should().NotContain("ValidateDataAnnotations");
        GeneratorAssertions.AssertNoErrors(result);
    }

    [Fact]
    public void Generator_Should_ReportError_When_PropertyTypeIsUnsupported()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class HostOptions
                                             {
                                                 public System.Collections.Generic.Dictionary<string, string> Headers { get; set; } = [];
                                             }
                                             """);

        GeneratorAssertions.AssertError(result, "LFOPT001");
        result.GeneratedSource.Should().NotContain("\"Headers\"");
    }

    [Fact]
    public void Generator_Should_ReportError_When_CollectionElementIsNotAValue()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             public sealed class Item;

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class HostOptions
                                             {
                                                 public Item[] Items { get; set; } = [];
                                             }
                                             """);

        GeneratorAssertions.AssertError(result, "LFOPT001");
    }

    [Fact]
    public void Generator_Should_ReportError_When_OptionTypeContainsItself()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             public sealed class Node
                                             {
                                                 public Node? Next { get; set; }
                                             }

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class TreeOptions
                                             {
                                                 public Node? Root { get; set; }
                                             }
                                             """);

        GeneratorAssertions.AssertError(result, "LFOPT002");
    }

    [Fact]
    public void Generator_Should_ReportErrorAndOmitRegistration_When_OptionTypeHasNoParameterlessConstructor()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class HostOptions(string version)
                                             {
                                                 public string Version { get; set; } = version;
                                             }
                                             """);

        GeneratorAssertions.AssertError(result, "LFOPT003");
        result.GeneratedSource.Should().NotContain("AddOptions");
    }

    [Fact]
    public void Generator_Should_ReportError_When_PropertyIsInitOnly()
    {
        var result = GeneratorTestHelper.Run("""
                                             namespace App;

                                             [Laneforge.DependencyInjection.Option]
                                             public sealed class HostOptions
                                             {
                                                 public string Version { get; init; } = "dev";
                                             }
                                             """);

        GeneratorAssertions.AssertError(result, "LFOPT004");
    }
}
