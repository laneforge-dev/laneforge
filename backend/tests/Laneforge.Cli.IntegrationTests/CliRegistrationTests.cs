using Laneforge.Agents;
using Laneforge.App;
using Laneforge.Cli.Common.Output;
using Laneforge.Common;
using Laneforge.Core.Common.Composition;
using Laneforge.DependencyInjection;
using Laneforge.Git;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Cli.IntegrationTests;

public sealed class CliRegistrationTests
{
    [Fact]
    public void AddCli_builds_a_validated_provider()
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
            .AddCli();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.Should().NotBeNull();
    }
}
