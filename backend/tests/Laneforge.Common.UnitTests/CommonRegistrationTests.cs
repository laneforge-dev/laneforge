using Laneforge.Common;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Common.UnitTests;

public sealed class CommonRegistrationTests
{
    [Fact]
    public void AddCommon_builds_a_validated_provider()
    {
        var services = new ServiceCollection().AddCommon();

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });

        provider.Should().NotBeNull();
    }
}
