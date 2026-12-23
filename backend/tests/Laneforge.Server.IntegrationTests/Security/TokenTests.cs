using System.Net;
using Laneforge.Server.IntegrationTests.Support;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Security;

public sealed class TokenTests : IAsyncLifetime
{
    private readonly ServerHarness _server = new(AppHarness.Create(), TestEndpoints.Map);

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Fact]
    public async Task Missing_token_is_unauthorized()
    {
        using var response = await _server.Anonymous.GetAsync(ApiRoutes.Health.Status, TestContext.Current.CancellationToken);

        response.Should().BeProblem(HttpStatusCode.Unauthorized, ErrorCodes.Unauthorized);
        response.Headers.WwwAuthenticate.ToString().Should().Be("Bearer");
    }

    [Fact]
    public async Task Wrong_token_is_unauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Health.Status);
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "wrong");

        using var response = await _server.Anonymous.SendAsync(request, TestContext.Current.CancellationToken);

        response.Should().BeProblem(HttpStatusCode.Unauthorized, ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task Ui_token_on_a_cli_endpoint_is_unauthorized()
    {
        using var response = await _server.Ui.GetAsync(TestEndpoints.CliOnly, TestContext.Current.CancellationToken);

        response.Should().BeProblem(HttpStatusCode.Unauthorized, ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task Cli_token_on_a_ui_endpoint_is_unauthorized()
    {
        using var response = await _server.Cli.GetAsync(ApiRoutes.Events.Stream, TestContext.Current.CancellationToken);

        response.Should().BeProblem(HttpStatusCode.Unauthorized, ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task Cli_token_on_a_cli_endpoint_is_accepted()
    {
        using var response = await _server.Cli.GetAsync(TestEndpoints.CliOnly, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Wrong_host_header_is_rejected()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Health.Status);
        request.Headers.Host = $"localhost:{_server.BaseAddress.Port}";

        using var response = await _server.Ui.SendAsync(request, TestContext.Current.CancellationToken);

        response.Should().BeProblem(HttpStatusCode.BadRequest, ErrorCodes.InvalidHost);
    }

    [Fact]
    public async Task Cors_preflight_allows_only_configured_origins()
    {
        using var allowed = await _server.Anonymous.SendAsync(Preflight("tauri://localhost"), TestContext.Current.CancellationToken);
        using var rejected = await _server.Anonymous.SendAsync(Preflight("https://evil.example"), TestContext.Current.CancellationToken);

        allowed.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal("tauri://localhost");
        rejected.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task Cors_preflight_allows_every_method_the_ui_sends(string method)
    {
        using var response = await _server.Anonymous.SendAsync(Preflight("tauri://localhost", method), TestContext.Current.CancellationToken);

        response.Headers.GetValues("Access-Control-Allow-Methods").Single().Split(',', StringSplitOptions.TrimEntries).Should().Contain(method);
    }

    private static HttpRequestMessage Preflight(string origin, string method = "GET")
    {
        var request = new HttpRequestMessage(HttpMethod.Options, ApiRoutes.Health.Status);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", method);
        request.Headers.Add("Access-Control-Request-Headers", "authorization");
        return request;
    }
}
