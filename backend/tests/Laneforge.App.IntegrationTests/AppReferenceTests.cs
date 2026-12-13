using Laneforge.Agents;
using Laneforge.App;
using Laneforge.Common;
using Laneforge.Git;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests;

public sealed class AppReferenceTests
{
    [Fact]
    public void App_composition_builds_a_validated_provider()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddCommon()
            .AddGit()
            .AddAgents()
            .AddApp();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.Should().NotBeNull();
    }
}
