using Laneforge.Core.Agents.Claude;
using Laneforge.Core.Common.Composition;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Laneforge.Core.UnitTests.Tests.Configuration;

public sealed class CoreOptionsRegistrationTests
{
    [Fact]
    public void AddCoreOptions_Should_BindConfiguration()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ClaudeCodeOptions:StopTimeout"] = "00:00:12"
            })
            .Build();
        using var provider = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddCoreOptions()
            .BuildServiceProvider();

        provider.GetRequiredService<IOptions<ClaudeCodeOptions>>().Value.StopTimeout
            .Should().Be(TimeSpan.FromSeconds(12));
    }
}
