using Laneforge.Agents;
using Laneforge.App;
using Laneforge.Common;
using Laneforge.Git;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.UnitTests;

public sealed class AppRegistrationTests
{
    [Fact]
    public void AddApp_builds_a_validated_provider()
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
