using Laneforge.Git;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Git.IntegrationTests;

public sealed class GitRegistrationTests
{
    [Fact]
    public void AddGit_builds_a_validated_provider()
    {
        var services = new ServiceCollection().AddGit();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.Should().NotBeNull();
    }
}
