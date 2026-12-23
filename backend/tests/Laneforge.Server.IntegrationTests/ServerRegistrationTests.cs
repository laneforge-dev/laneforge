using Laneforge.App.Abstraction.Events;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Server.IntegrationTests;

public sealed class ServerRegistrationTests
{
    [Fact]
    public async Task Server_builds_a_validated_provider_and_starts()
    {
        await using var server = new ServerHarness();

        await server.InitializeAsync();

        server.App.Services.GetRequiredService<IClientEventStream>().Should().NotBeNull();
    }
}
