using System.Net;
using System.Net.Http.Json;
using System.Text;
using Laneforge.Agents.Models.Hooks;
using Laneforge.Contracts.Json;
using Laneforge.Contracts.Live.Models;
using Laneforge.Contracts.Sessions.Models;
using Laneforge.Contracts.Sessions.Responses;
using Laneforge.Server.IntegrationTests.Support;
using Laneforge.Testing.Agents;
using Laneforge.Testing.Assertions;
using Laneforge.Testing.Async;
using Laneforge.Testing.Hosting;

namespace Laneforge.Server.IntegrationTests.Sessions;

public sealed class SessionEndpointTests : IAsyncLifetime
{
    private readonly FakeAgent _agent = FakeAgent.Exclusive();
    private readonly ServerHarness _server;

    public SessionEndpointTests()
    {
        _agent.Hooks.OnParse(AgentHookKind.Stop, new TurnStoppedHookRequest("unknown", null, false, ReadOnlyMemory<byte>.Empty));
        _server = new ServerHarness(AppHarness.Create().WithFakeAgent(_agent));
    }

    public ValueTask InitializeAsync() => _server.InitializeAsync();

    public ValueTask DisposeAsync() => _server.DisposeAsync();

    [Theory]
    [InlineData("/api/agents")]
    [InlineData("/api/pending-inputs")]
    [InlineData("/api/session-imports")]
    public async Task Ui_collections_answer(string path)
    {
        using var response = await _server.Ui.GetAsync(path, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Sessions_are_empty_at_first()
    {
        var page = await _server.Ui.Http.GetFromJsonAsync<GetSessionsResponse>(ApiRoutes.Agents.Collection, TestContext.Current.CancellationToken);

        page!.Sessions.Should().BeEmpty();
        page.Next.Should().BeNull();
    }

    [Theory]
    [InlineData("?take=0")]
    [InlineData("?take=501")]
    [InlineData("?after=not-a-cursor")]
    public async Task Session_list_rejects_invalid_paging(string query)
    {
        using var response = await _server.Ui.GetAsync(ApiRoutes.Agents.Collection + query, TestContext.Current.CancellationToken);

        response.Should().HaveStatusCode(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Unknown_session_is_not_found()
    {
        using var response = await _server.Ui.GetAsync($"/api/agents/{Guid.NewGuid()}", TestContext.Current.CancellationToken);

        response.Should().HaveStatusCode(HttpStatusCode.NotFound);
    }

    [Theory]
    [InlineData("GET", "/api/agents/nope")]
    [InlineData("GET", "/api/agents/nope/events")]
    [InlineData("POST", "/api/agents/nope/stop")]
    [InlineData("GET", "/api/agents/nope/media")]
    public async Task Malformed_session_id_is_not_found(string method, string path)
    {
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await _server.Ui.Http.SendAsync(request, TestContext.Current.CancellationToken);

        response.Should().HaveStatusCode(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Hook_for_an_unknown_session_answers_no_content()
    {
        using var response = await PostHookAsync(_server.Cli, "stop");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Unknown_hook_kind_is_not_found()
    {
        using var response = await PostHookAsync(_server.Cli, "not-a-hook");

        response.Should().BeProblem(HttpStatusCode.NotFound, "Hook.Unsupported");
    }

    [Fact]
    public async Task Waiting_hook_ends_when_the_app_stops()
    {
        var session = await _server.AddSessionAsync();
        await _server.CommitAsync(work =>
        {
            session.ExternalSessionId = "ext-1";
            session.Kind = AgentSessionKindContract.Observed;
            work.Store.AgentSessions.Update(session);
        });
        _agent.Hooks.OnParse(AgentHookKind.Wait, new WaitingHookRequest("ext-1", null, ReadOnlyMemory<byte>.Empty));
        var waiting = PostHookAsync(_server.Cli, "wait");
        await Task.Delay(TimeSpan.FromMilliseconds(500), TestContext.Current.CancellationToken);
        waiting.IsCompleted.Should().BeFalse();

        _server.Application.Lifetime.StopApplication();

        using var response = await waiting.WaitAsync(TestTimeouts.Default, TestContext.Current.CancellationToken);
        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Hook_that_arrives_while_the_app_stops_is_unavailable()
    {
        _agent.Hooks.OnParse(AgentHookKind.Wait, new WaitingHookRequest("ext-1", null, ReadOnlyMemory<byte>.Empty));
        _server.Application.Lifetime.StopApplication();

        using var response = await PostHookAsync(_server.Cli, "wait");

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Hooks_need_the_cli_token()
    {
        using var response = await PostHookAsync(_server.Ui, "stop");

        response.Should().BeProblem(HttpStatusCode.Unauthorized, ErrorCodes.Unauthorized);
    }

    [Fact]
    public async Task Launcher_report_returns_a_decision()
    {
        var report = new LauncherReport(_agent.Descriptor.Id.Value, "ext-1", Guid.NewGuid(), 4242, LauncherPhase.Exited);

        using var response = await _server.Cli.Http.PostAsJsonAsync(ApiRoutes.Live.Launcher(_agent.Descriptor.Id.Value), report, TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        (await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken)).Should().ContainEquivalentOf("blocked");
    }

    [Fact]
    public async Task Import_of_an_unknown_session_is_skipped()
    {
        using var response = await _server.Ui.Http.PostAsJsonAsync(
            ApiRoutes.SessionImports.Collection,
            new { sessions = new[] { new SessionImportKeyContract(_agent.Descriptor.Id.Value, "missing") } },
            TestContext.Current.CancellationToken);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync(ContractsJsonContext.Default.ImportSessionsResponse, TestContext.Current.CancellationToken);
        body!.Skipped.Should().ContainSingle();
    }

    private Task<HttpResponseMessage> PostHookAsync(ServerHttpClient client, string kind) =>
        client.Http.PostAsync(
            ApiRoutes.Hooks.For(_agent.Descriptor.Id.Value, kind),
            new StringContent("{}", Encoding.UTF8, "application/json"),
            TestContext.Current.CancellationToken);
}
