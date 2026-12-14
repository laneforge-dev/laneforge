using Laneforge.App.Abstraction;
using Laneforge.Testing.Hosting;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.App.IntegrationTests;

public sealed class AppReferenceTests
{
    [Fact]
    public async Task App_composition_starts_with_the_store_and_fake_modules()
    {
        await using var harness = AppHarness.Create().Build();

        await harness.InitializeAsync();

        harness.Services.GetRequiredService<IAppStartup>().Should().NotBeNull();
    }
}
