using Laneforge.App;
using Laneforge.Common;
using Laneforge.Server;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Server.IntegrationTests;

public sealed class ServerRegistrationTests
{
    [Fact]
    public void AddServer_builds_a_validated_provider()
    {
        var services = new ServiceCollection()
            .AddLogging()
            .AddCommon()
            .AddApp()
            .AddServer();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.Should().NotBeNull();
    }
}
