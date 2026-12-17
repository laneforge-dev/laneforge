using Laneforge.App.Abstraction;
using Laneforge.App.Abstraction.Events;
using Laneforge.App.Events;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.UnitTests;

public sealed class AppRegistrationTests
{
    [Fact]
    public async Task AddApp_builds_a_validated_provider_with_one_client_event_stream()
    {
        await using var harness = AppHarness.Create().Build();
        await harness.InitializeAsync();

        harness.Services.GetRequiredService<IAppStartup>().Should().NotBeNull();
        harness.Services.GetRequiredService<IClientEventPublisher>()
            .Should().BeSameAs(harness.Services.GetRequiredService<IClientEventStream>())
            .And.BeSameAs(harness.Services.GetRequiredService<ClientEventStream>());
    }
}
