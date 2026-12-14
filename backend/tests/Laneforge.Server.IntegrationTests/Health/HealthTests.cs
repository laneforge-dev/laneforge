using System.Net;
using System.Net.Http.Json;
using Laneforge.Contracts.Features.Health.Endpoints.GetHealth;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Health;

public sealed class HealthTests : IAsyncLifetime
{
    private readonly ServerHarness _server = new();

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task Ui_and_cli_tokens_are_both_accepted()
    {
        using var ui = await _server.Ui.GetAsync(ApiRoutes.Health.Status, TestContext.Current.CancellationToken);
        using var cli = await _server.Cli.GetAsync(ApiRoutes.Health.Status, TestContext.Current.CancellationToken);

        ui.StatusCode.Should().Be(HttpStatusCode.OK);
        cli.StatusCode.Should().Be(HttpStatusCode.OK);
        (await ui.Content.ReadFromJsonAsync<GetHealthResponse>(TestContext.Current.CancellationToken))!.Status.Should().Be("ok");
    }
}
