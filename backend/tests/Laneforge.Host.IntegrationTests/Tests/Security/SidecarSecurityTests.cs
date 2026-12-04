using Laneforge.Contracts.Features.Health.Endpoints.GetHealth;

namespace Laneforge.Host.IntegrationTests.Tests.Security;

public sealed class SidecarSecurityTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task GetHealth_Should_Return401WithErrorCode_When_TokenIsMissing()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var client = server.CreateClient(null);

        using var response = await client.GetAsync(ApiRoutes.Health.Status, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        response.Headers.WwwAuthenticate.Should().ContainSingle(header => header.Scheme == "Bearer");
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task GetHealth_Should_Return401_When_TokenIsWrong()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var client = server.CreateClient("wrong-token");

        using var response = await client.GetAsync(ApiRoutes.Health.Status, Token);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.Unauthorized);
    }

    [Theory]
    [InlineData("localhost")]
    [InlineData("evil.example")]
    [InlineData("127.0.0.1")]
    public async Task GetHealth_Should_Return400WithInvalidHost_When_HostHeaderIsNotLoopbackPort(string host)
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var request = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Health.Status);
        request.Headers.Host = host == "127.0.0.1" ? host : $"{host}:{server.Port}";

        using var response = await server.Client.SendAsync(request, Token);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await ProblemResponse.ReadAsync(response, Token)).ErrorCode.Should().Be(ErrorCodes.InvalidHost);
    }

    [Fact]
    public async Task GetHealth_Should_ReturnStatusAndConfiguredVersion_When_TokenIsValid()
    {
        await using var server = await HostTestServer.StartAsync(
            new Dictionary<string, string?> { ["HealthOptions:Version"] = "9.9.9-test" },
            Token);

        using var response = await server.Client.GetAsync(ApiRoutes.Health.Status, Token);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
        var health = await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.GetHealthResponse, Token);
        health.Should().Be(new GetHealthResponse("ok", "9.9.9-test"));
    }

    [Theory]
    [InlineData("tauri://localhost")]
    [InlineData("http://tauri.localhost")]
    [InlineData("http://localhost:1420")]
    public async Task Preflight_Should_AllowWithoutToken_When_OriginIsTheApp(string origin)
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var client = server.CreateClient(null);
        using var request = Preflight(origin);

        using var response = await client.SendAsync(request, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        response.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal(origin);
        string.Join(",", response.Headers.GetValues("Access-Control-Allow-Headers")).ToLowerInvariant().Should().Contain("authorization");
    }

    [Fact]
    public async Task Preflight_Should_NotAllowOrigin_When_OriginIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var client = server.CreateClient(null);
        using var request = Preflight("https://evil.example");

        using var response = await client.SendAsync(request, Token);

        response.Headers.Contains("Access-Control-Allow-Origin").Should().BeFalse();
    }

    [Fact]
    public async Task GetHealth_Should_ReturnAllowOriginAndStillRequireToken_When_OriginIsTheApp()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        using var withToken = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Health.Status);
        withToken.Headers.Add("Origin", "tauri://localhost");
        using var anonymous = server.CreateClient(null);
        using var withoutToken = new HttpRequestMessage(HttpMethod.Get, ApiRoutes.Health.Status);
        withoutToken.Headers.Add("Origin", "tauri://localhost");

        using var allowed = await server.Client.SendAsync(withToken, Token);
        using var rejected = await anonymous.SendAsync(withoutToken, Token);

        allowed.StatusCode.Should().Be(HttpStatusCode.OK);
        allowed.Headers.GetValues("Access-Control-Allow-Origin").Should().Equal("tauri://localhost");
        rejected.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    private static HttpRequestMessage Preflight(string origin)
    {
        var request = new HttpRequestMessage(HttpMethod.Options, ApiRoutes.Health.Status);
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");
        return request;
    }
}
