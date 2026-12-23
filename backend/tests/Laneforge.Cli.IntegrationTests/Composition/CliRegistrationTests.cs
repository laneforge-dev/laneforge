using Laneforge.Cli.Output;
using Laneforge.Git.Abstraction;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests.Composition;

public sealed class CliRegistrationTests
{
    private static readonly TerminalStreams Streams = new(TextWriter.Null, TextWriter.Null, Stream.Null, Stream.Null, Stream.Null);
    private static readonly ServiceProviderOptions Validated = new() { ValidateOnBuild = true, ValidateScopes = true };

    [Fact]
    public void Command_services_build_a_validated_provider()
    {
        using var provider = new ServiceCollection()
            .AddSingleton(new CliGlobalOptions(false))
            .AddCommandServices(Streams)
            .AddSingleton<IGit>(new FakeGit())
            .BuildServiceProvider(Validated);

        provider.Should().NotBeNull();
    }

    [Fact]
    public void Hook_services_resolve_the_hook_command_without_app_and_git()
    {
        var services = new ServiceCollection().AddHookServices(Streams);

        using var provider = services.BuildServiceProvider();

        provider.GetRequiredService<Laneforge.Cli.Commands.Hooks.HookCommand>().Should().NotBeNull();
        services.Should().NotContain(service => service.ServiceType == typeof(IGit));
    }
}
