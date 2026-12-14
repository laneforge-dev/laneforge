using Laneforge.Agents;
using Laneforge.App;
using Laneforge.Cli.Common.Output;
using Laneforge.Common;
using Laneforge.Core.Common.Composition;
using Laneforge.DependencyInjection;
using Laneforge.Git;
using Laneforge.Git.Abstraction;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests;

public sealed class CliRegistrationTests
{
    [Fact]
    public void AddCli_builds_a_validated_provider_with_fake_git()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddSingleton(new CliGlobalOptions(false))
            .AddSingleton(new TerminalStreams(TextWriter.Null, TextWriter.Null))
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddLaneforgeCoreServices()
            .AddCoreOptions()
            .AddCommon()
            .AddGit()
            .AddAgents()
            .AddApp()
            .AddSingleton<IGit>(new FakeGit())
            .AddCli();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.Should().NotBeNull();
    }
}
