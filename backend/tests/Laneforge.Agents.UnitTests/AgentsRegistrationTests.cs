using Laneforge.Agents.Abstraction;
using Laneforge.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Agents.UnitTests;

public sealed class AgentsRegistrationTests
{
    [Fact]
    public void AddAgents_builds_a_validated_provider_with_both_agents()
    {
        var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(new ConfigurationBuilder().Build())
            .AddLogging()
            .AddCommon()
            .AddAgents();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.GetRequiredService<IAgentFactory>().All.Select(agent => agent.Descriptor.Id.Value)
            .Should().BeEquivalentTo("claude-code", "codex");
    }
}
