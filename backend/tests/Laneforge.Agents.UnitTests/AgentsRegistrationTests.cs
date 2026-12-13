using Laneforge.Agents;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Agents.UnitTests;

public sealed class AgentsRegistrationTests
{
    [Fact]
    public void AddAgents_builds_a_validated_provider()
    {
        var services = new ServiceCollection().AddAgents();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.Should().NotBeNull();
    }
}
