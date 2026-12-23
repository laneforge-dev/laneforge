using System.Net;
using Laneforge.Server.IntegrationTests.Support;
using Laneforge.Server.TestMode;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.TestMode;

public sealed class TestModeTests
{
    [Fact]
    public async Task Reset_endpoint_does_not_exist_without_test_mode()
    {
        await using var server = new ServerHarness();
        await server.InitializeAsync();

        using var response = await PostResetAsync(server);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Reset_endpoint_empties_the_store_in_test_mode()
    {
        await using var server = new ServerHarness(new AppHarnessBuilder().WithConfiguration(TestModeEndpoints.Variable, "1"));
        await server.InitializeAsync();
        var session = await server.AddSessionAsync();
        var settings = Path.Combine(server.DataRoot, "settings", "stale.json");
        Directory.CreateDirectory(Path.GetDirectoryName(settings)!);
        await File.WriteAllTextAsync(settings, "{}", TestContext.Current.CancellationToken);

        using var response = await PostResetAsync(server);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var repositories = await server.Ui.GetAsync("/api/repos", TestContext.Current.CancellationToken);
        (await repositories.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().Be("[]");
        using var agent = await server.Ui.GetAsync($"/api/agents/{session.Id}", TestContext.Current.CancellationToken);
        agent.StatusCode.Should().Be(HttpStatusCode.NotFound);
        File.Exists(settings).Should().BeFalse();
    }

    [Fact]
    public async Task Reset_restores_the_settings_seed()
    {
        var seed = Directory.CreateTempSubdirectory("laneforge-seed-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(seed.FullName, "general.json"), "{\"seeded\":true}", TestContext.Current.CancellationToken);
            await using var server = new ServerHarness(new AppHarnessBuilder()
                .WithConfiguration(TestModeEndpoints.Variable, "1")
                .WithConfiguration("Laneforge:App:Reset:SettingsSeed", seed.FullName));
            await server.InitializeAsync();

            using var response = await PostResetAsync(server);

            response.StatusCode.Should().Be(HttpStatusCode.NoContent);
            (await File.ReadAllTextAsync(Path.Combine(server.DataRoot, "settings", "general.json"), TestContext.Current.CancellationToken))
                .Should().Be("{\"seeded\":true}");
        }
        finally
        {
            seed.Delete(recursive: true);
        }
    }

    private static Task<HttpResponseMessage> PostResetAsync(ServerHarness server) =>
        server.Ui.SendAsync(new HttpRequestMessage(HttpMethod.Post, TestModeEndpoints.Reset), TestContext.Current.CancellationToken);
}
