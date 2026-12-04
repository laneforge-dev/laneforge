namespace Laneforge.SourceGenerators.UnitTests.Tests.Options;

public sealed class OptionBindingTests
{
    private const string Source = """
                                  using System;
                                  using System.Collections.Generic;

                                  namespace App;

                                  public enum AgentMode
                                  {
                                      ReadOnly,
                                      EditWorktree
                                  }

                                  public class AgentDefaults
                                  {
                                      public int MaxTurns { get; set; } = 10;
                                  }

                                  public sealed class ClaudeOptions : AgentDefaults
                                  {
                                      public string Path { get; set; } = "claude";
                                      public TimeSpan Timeout { get; set; }
                                      public string[] Arguments { get; set; } = [];
                                  }

                                  public sealed class StoreOptions
                                  {
                                      public string File { get; set; } = "laneforge.db";
                                  }

                                  [Laneforge.DependencyInjection.Option]
                                  public sealed class HostOptions
                                  {
                                      public string Version { get; set; } = "dev";
                                      public bool Verbose { get; set; }
                                      public int Port { get; set; }
                                      public long MaxBytes { get; set; }
                                      public double Ratio { get; set; }
                                      public decimal Price { get; set; }
                                      public Guid InstallationId { get; set; }
                                      public Uri? Endpoint { get; set; }
                                      public AgentMode Mode { get; set; }
                                      public int? Retries { get; set; }
                                      public List<int> Ports { get; set; } = [];
                                      public ClaudeOptions? Claude { get; set; }
                                      public StoreOptions Store { get; } = new();
                                      public string Computed => Version + "!";
                                  }
                                  """;

    [Fact]
    public void Binding_Should_SetEverySupportedProperty_When_ConfigurationHasValues()
    {
        var options = GeneratedOptions.Resolve(Source, "App.HostOptions", new Dictionary<string, string?>
        {
            ["HostOptions:Version"] = "1.2.3",
            ["HostOptions:Verbose"] = "true",
            ["HostOptions:Port"] = "8080",
            ["HostOptions:MaxBytes"] = "5000000000",
            ["HostOptions:Ratio"] = "0.75",
            ["HostOptions:Price"] = "19.99",
            ["HostOptions:InstallationId"] = "5d2c1f8e-3a7b-4c9d-8e6f-1a2b3c4d5e6f",
            ["HostOptions:Endpoint"] = "http://127.0.0.1:4000/api",
            ["HostOptions:Mode"] = "editworktree",
            ["HostOptions:Retries"] = "3",
            ["HostOptions:Ports:0"] = "1420",
            ["HostOptions:Ports:1"] = "1421",
            ["HostOptions:Claude:Path"] = "/usr/local/bin/claude",
            ["HostOptions:Claude:Timeout"] = "00:05:00",
            ["HostOptions:Claude:MaxTurns"] = "25",
            ["HostOptions:Claude:Arguments:0"] = "--verbose",
            ["HostOptions:Store:File"] = "custom.db"
        });

        GeneratedOptions.Get(options, "Version").Should().Be("1.2.3");
        GeneratedOptions.Get(options, "Verbose").Should().Be(true);
        GeneratedOptions.Get(options, "Port").Should().Be(8080);
        GeneratedOptions.Get(options, "MaxBytes").Should().Be(5_000_000_000L);
        GeneratedOptions.Get(options, "Ratio").Should().Be(0.75);
        GeneratedOptions.Get(options, "Price").Should().Be(19.99m);
        GeneratedOptions.Get(options, "InstallationId").Should().Be(Guid.Parse("5d2c1f8e-3a7b-4c9d-8e6f-1a2b3c4d5e6f"));
        GeneratedOptions.Get(options, "Endpoint").Should().Be(new Uri("http://127.0.0.1:4000/api"));
        GeneratedOptions.Get(options, "Mode")!.ToString().Should().Be("EditWorktree");
        GeneratedOptions.Get(options, "Retries").Should().Be(3);
        GeneratedOptions.Get(options, "Ports").Should().BeEquivalentTo(new List<int> { 1420, 1421 });
        GeneratedOptions.Get(options, "Claude.Path").Should().Be("/usr/local/bin/claude");
        GeneratedOptions.Get(options, "Claude.Timeout").Should().Be(TimeSpan.FromMinutes(5));
        GeneratedOptions.Get(options, "Claude.MaxTurns").Should().Be(25);
        GeneratedOptions.Get(options, "Claude.Arguments").Should().BeEquivalentTo(new[] { "--verbose" });
        GeneratedOptions.Get(options, "Store.File").Should().Be("custom.db");
    }

    [Fact]
    public void Binding_Should_KeepDefaults_When_KeysAreMissing()
    {
        var options = GeneratedOptions.Resolve(Source, "App.HostOptions", new Dictionary<string, string?>());

        GeneratedOptions.Get(options, "Version").Should().Be("dev");
        GeneratedOptions.Get(options, "Port").Should().Be(0);
        GeneratedOptions.Get(options, "Retries").Should().BeNull();
        GeneratedOptions.Get(options, "Claude").Should().BeNull();
        GeneratedOptions.Get(options, "Store.File").Should().Be("laneforge.db");
    }

    [Fact]
    public void Binding_Should_ThrowWithKeyPath_When_ValueCannotBeParsed()
    {
        var act = () => GeneratedOptions.Resolve(Source, "App.HostOptions", new Dictionary<string, string?>
        {
            ["HostOptions:Claude:MaxTurns"] = "many"
        });

        act.Should().Throw<InvalidOperationException>()
            .WithMessage("*'many'*'HostOptions:Claude:MaxTurns'*'int'*");
    }

    [Fact]
    public void Binding_Should_ThrowWithItemPath_When_CollectionItemCannotBeParsed()
    {
        var act = () => GeneratedOptions.Resolve(Source, "App.HostOptions", new Dictionary<string, string?>
        {
            ["HostOptions:Ports:0"] = "1420",
            ["HostOptions:Ports:1"] = "high"
        });

        act.Should().Throw<InvalidOperationException>().WithMessage("*'HostOptions:Ports:1'*");
    }
}
