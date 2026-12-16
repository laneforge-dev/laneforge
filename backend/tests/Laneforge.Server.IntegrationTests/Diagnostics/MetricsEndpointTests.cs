using System.Net;
using System.Net.Http.Json;
using Laneforge.Contracts.Common;
using Laneforge.Contracts.Diagnostics.Responses;
using Laneforge.Contracts.Json;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Diagnostics;

public sealed class MetricsEndpointTests : IAsyncLifetime
{
    private readonly ServerHarness _server = new(AppHarness.Create());

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task Handler_duration_appears_after_a_request()
    {
        (await _server.Ui.GetAsync(ApiRoutes.Agents.Collection, Token)).EnsureSuccessStatusCode();

        var metrics = await _server.Ui.Http.GetFromJsonAsync(ApiRoutes.Diagnostics.Metrics, ContractsJsonContext.Default.GetMetricsResponse, Token);

        metrics!.Metrics.Should().Contain(metric =>
            metric.Meter == "Laneforge.App" && metric.Name == "app.handler.duration" && metric.Unit == "ms"
            && metric.Tags["outcome"] == "ok" && metric.Count > 0);
        metrics.Metrics.Should().OnlyContain(metric => metric.Meter.StartsWith("Laneforge.", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Only_the_ui_token_reads_metrics()
    {
        (await _server.Cli.GetAsync(ApiRoutes.Diagnostics.Metrics, Token)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await _server.Anonymous.GetAsync(ApiRoutes.Diagnostics.Metrics, Token)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
