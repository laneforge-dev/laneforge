using System.Text.Json;
using Laneforge.Contracts.Features.Events.Models;
using Laneforge.Core.Abstraction.Store;
using Laneforge.Core.Store.Models;
using Laneforge.Core.Store.Queries;
using Microsoft.Extensions.DependencyInjection;

namespace Laneforge.Host.IntegrationTests.Tests.LiveSessions;

public sealed class LiveMessageQueueTests : IDisposable
{
    private const string Marker = "The user sent this message through Laneforge.";

    private static readonly TimeSpan WaitTimeout = TimeSpan.FromSeconds(15);

    private readonly string _shared = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
    private readonly GitTestRepository _repository = GitTestRepository.Create();

    private static CancellationToken Token => TestContext.Current.CancellationToken;

    private Dictionary<string, string?> Settings => new(StringComparer.Ordinal)
    {
        ["StoreOptions:DatabasePath"] = Path.Combine(_shared, "laneforge.db"),
        ["ObservedSessionsOptions:ClaudeProjectsPath"] = Path.Combine(_shared, "claude-projects"),
        ["ObservedSessionsOptions:CodexSessionsPath"] = Path.Combine(_shared, "codex-sessions")
    };

    public void Dispose()
    {
        _repository.Dispose();
        if (Directory.Exists(_shared))
        {
            Directory.Delete(_shared, recursive: true);
        }
    }

    [Fact]
    public async Task ClaudeStopHook_Should_DeliverQueuedMessage_When_HostRestartedBeforeDelivery()
    {
        string externalId;
        AgentSessionContract queued;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            using var hookClient = await HookApi.CreateClientAsync(first, Token);
            (externalId, var session) = await CreateClaudeAsync(first);
            (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
            using var send = await AgentApi.PostMessageAsync(first.Client, session.Id, "Survive the restart", Token);
            queued = (await send.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        using var secondHooks = await HookApi.CreateClientAsync(second, Token);
        var restored = await AgentApi.GetSessionAsync(second.Client, queued.Id, Token);
        using var stop = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);
        var output = (await stop.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.ClaudeStopHookOutputContract, Token))!;
        using var again = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);
        var delivered = await AgentApi.GetSessionAsync(second.Client, queued.Id, Token);
        var stored = await FindAsync(second, queued.QueuedMessages.Single().Id);

        queued.QueuedMessages.Single().State.Should().Be(QueuedAgentMessageStateContract.Queued);
        restored.IsConnected.Should().BeFalse();
        restored.QueuedMessages.Select(message => message.Text).Should().Equal("Survive the restart");
        output.Decision.Should().Be("block");
        output.Reason.Should().StartWith(Marker).And.EndWith("Survive the restart");
        again.StatusCode.Should().Be(HttpStatusCode.NoContent);
        delivered.QueuedMessages.Should().BeEmpty();
        stored!.State.Should().Be(LiveMessageState.Delivered);
    }

    [Fact]
    public async Task ClaudeWaitHook_Should_DeliverQueuedMessage_When_HostRestartedBeforeDelivery()
    {
        string externalId;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            using var hookClient = await HookApi.CreateClientAsync(first, Token);
            (externalId, var session) = await CreateClaudeAsync(first);
            (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
            (await AgentApi.PostMessageAsync(first.Client, session.Id, "Wake up after restart", Token)).Dispose();
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        using var secondHooks = await HookApi.CreateClientAsync(second, Token);
        using var wait = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.ClaudeCodeWait, externalId, Token);
        using var stop = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);

        wait.StatusCode.Should().Be(HttpStatusCode.OK);
        (await wait.Content.ReadAsStringAsync(Token)).Should().StartWith(Marker).And.EndWith("Wake up after restart");
        stop.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task CodexStopHook_Should_DeliverQueuedMessage_When_HostRestartedBeforeDelivery()
    {
        string externalId;
        Guid sessionId;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            using var hookClient = await HookApi.CreateClientAsync(first, Token);
            (externalId, var session) = await CreateCodexAsync(first);
            sessionId = session.Id;
            (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexSessionStart, externalId, Token)).Dispose();
            (await AgentApi.PostMessageAsync(first.Client, session.Id, "Codex survives too", Token)).Dispose();
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        using var secondHooks = await HookApi.CreateClientAsync(second, Token);
        using var stop = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.CodexStop, externalId, Token);
        var output = (await stop.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.CodexStopHookOutputContract, Token))!;
        using var again = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.CodexStop, externalId, Token);

        output.Decision.Should().Be("block");
        output.Reason.Should().EndWith("Codex survives too");
        again.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await AgentApi.GetSessionAsync(second.Client, sessionId, Token)).QueuedMessages.Should().BeEmpty();
    }

    [Fact]
    public async Task StopHook_Should_NotDeliverAgain_When_HostRestartsAfterPickup()
    {
        string externalId;
        Guid messageId;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            using var hookClient = await HookApi.CreateClientAsync(first, Token);
            (externalId, var session) = await CreateClaudeAsync(first);
            (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
            using var send = await AgentApi.PostMessageAsync(first.Client, session.Id, "Only once", Token);
            messageId = (await send.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!
                .QueuedMessages.Single().Id;
            (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token)).Dispose();
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        using var secondHooks = await HookApi.CreateClientAsync(second, Token);
        using var stop = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);

        stop.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindAsync(second, messageId))!.State.Should().Be(LiveMessageState.Delivered);
    }

    [Fact]
    public async Task StopHooks_Should_DeliverMessageToOnlyOneCaller_When_TheyRunConcurrently()
    {
        await using var server = await HostTestServer.StartAsync(Settings, Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateClaudeAsync(server);
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
        (await AgentApi.PostMessageAsync(server.Client, session.Id, "Exactly once", Token)).Dispose();

        var responses = await Task.WhenAll(Enumerable.Range(0, 4)
            .Select(_ => HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token)));
        try
        {
            responses.Count(response => response.StatusCode == HttpStatusCode.OK).Should().Be(1);
            responses.Count(response => response.StatusCode == HttpStatusCode.NoContent).Should().Be(3);
        }
        finally
        {
            foreach (var response in responses)
            {
                response.Dispose();
            }
        }
    }

    [Fact]
    public async Task SessionEnd_Should_DropQueuedMessagesAndNeverDeliverThem_When_HostRestarts()
    {
        string externalId;
        Guid messageId;
        Guid sessionId;
        AgentMessageUpdatedContract dropped;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            using var hookClient = await HookApi.CreateClientAsync(first, Token);
            (externalId, var session) = await CreateClaudeAsync(first);
            sessionId = session.Id;
            (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
            using var send = await AgentApi.PostMessageAsync(first.Client, session.Id, "Too late", Token);
            messageId = (await send.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!
                .QueuedMessages.Single().Id;
            using var reader = await OpenEventsAsync(first);

            (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionEnd, externalId, Token)).Dispose();
            dropped = await ReadMessageUpdateAsync(reader, messageId);
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        using var secondHooks = await HookApi.CreateClientAsync(second, Token);
        var restored = await AgentApi.GetSessionAsync(second.Client, sessionId, Token);
        using var stop = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);

        dropped.AgentId.Should().Be(sessionId);
        dropped.Message.State.Should().Be(QueuedAgentMessageStateContract.Dropped);
        dropped.Message.Text.Should().Be("Too late");
        restored.QueuedMessages.Should().BeEmpty();
        stop.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindAsync(second, messageId))!.State.Should().Be(LiveMessageState.Dropped);
    }

    [Fact]
    public async Task CodexSessionEnd_Should_DropQueuedMessages()
    {
        await using var server = await HostTestServer.StartAsync(Settings, Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateCodexAsync(server);
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexSessionStart, externalId, Token)).Dispose();
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Never seen", Token);
        var messageId = (await send.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!
            .QueuedMessages.Single().Id;

        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexSessionEnd, externalId, Token)).Dispose();
        using var stop = await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.CodexStop, externalId, Token);

        stop.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindAsync(server, messageId))!.State.Should().Be(LiveMessageState.Dropped);
    }

    [Fact]
    public async Task StopHook_Should_PublishDeliveredState_When_MessageIsHandedToTheHook()
    {
        await using var server = await HostTestServer.StartAsync(Settings, Token);
        using var hookClient = await HookApi.CreateClientAsync(server, Token);
        var (externalId, session) = await CreateClaudeAsync(server);
        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
        using var send = await AgentApi.PostMessageAsync(server.Client, session.Id, "Tell me when", Token);
        var messageId = (await send.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!
            .QueuedMessages.Single().Id;
        using var reader = await OpenEventsAsync(server);

        (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token)).Dispose();
        var delivered = await ReadMessageUpdateAsync(reader, messageId);

        delivered.AgentId.Should().Be(session.Id);
        delivered.Message.State.Should().Be(QueuedAgentMessageStateContract.Delivered);
        delivered.Message.UpdatedAt.Should().BeOnOrAfter(delivered.Message.CreatedAt);
    }

    [Fact]
    public async Task CancelMessage_Should_RemoveStoredMessage_When_NotDeliveredYet()
    {
        Guid messageId;
        string externalId;
        await using (var first = await HostTestServer.StartAsync(Settings, Token))
        {
            using var hookClient = await HookApi.CreateClientAsync(first, Token);
            (externalId, var session) = await CreateClaudeAsync(first);
            (await HookApi.PostAsync(hookClient, ApiRoutes.Hooks.ClaudeCodeSessionStart, externalId, Token)).Dispose();
            using var send = await AgentApi.PostMessageAsync(first.Client, session.Id, "Never mind", Token);
            messageId = (await send.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!
                .QueuedMessages.Single().Id;
            (await first.Client.DeleteAsync(
                AgentApi.Route(ApiRoutes.Agents.QueuedMessage, session.Id).Replace("{messageId}", messageId.ToString()),
                Token)).Dispose();
        }

        await using var second = await HostTestServer.StartAsync(Settings, Token);
        using var secondHooks = await HookApi.CreateClientAsync(second, Token);
        using var stop = await HookApi.PostAsync(secondHooks, ApiRoutes.Hooks.ClaudeCodeStop, externalId, Token);

        stop.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await FindAsync(second, messageId)).Should().BeNull();
    }

    private static Task<LiveMessage?> FindAsync(HostTestServer server, Guid messageId) =>
        server.InScopeAsync(services => services.GetRequiredService<ILaneforgeDatabase>().LiveMessages.FindAsync(messageId, Token));

    private async Task<(string ExternalId, AgentSessionContract Session)> CreateClaudeAsync(HostTestServer server)
    {
        await RegisterWorkspaceAsync(server);
        return await ObservedSessionApi.CreateClaudeAsync(server, _repository.Path, null, Token);
    }

    private async Task<(string ExternalId, AgentSessionContract Session)> CreateCodexAsync(HostTestServer server)
    {
        await RegisterWorkspaceAsync(server);
        return await ObservedSessionApi.CreateCodexAsync(server, _repository.Path, null, Token);
    }

    private async Task RegisterWorkspaceAsync(HostTestServer server)
    {
        await HostApi.RegisterAsync(server.Client, _repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
    }

    private static async Task<ServerSentEventReader> OpenEventsAsync(HostTestServer server)
    {
        var stream = await server.Client.GetAsync(ApiRoutes.Events.Stream, HttpCompletionOption.ResponseHeadersRead, Token);
        var reader = new ServerSentEventReader(await stream.Content.ReadAsStreamAsync(Token));
        await reader.ReadUntilAsync(serverEvent => serverEvent.Type == ServerEventTypes.Ready, WaitTimeout, Token);
        return reader;
    }

    private static async Task<AgentMessageUpdatedContract> ReadMessageUpdateAsync(ServerSentEventReader reader, Guid messageId)
    {
        var serverEvent = await reader.ReadUntilAsync(
            candidate => candidate.Type == ServerEventTypes.AgentMessageUpdated
                         && JsonSerializer.Deserialize(candidate.Data, LaneforgeJsonContext.Default.AgentMessageUpdatedContract)!
                             .Message.Id == messageId,
            WaitTimeout,
            Token);
        return JsonSerializer.Deserialize(serverEvent.Data, LaneforgeJsonContext.Default.AgentMessageUpdatedContract)!;
    }
}
