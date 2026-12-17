using Laneforge.Agents.Exceptions;
using Laneforge.Agents.Models.Events;
using Laneforge.Agents.Models.Sessions;

namespace Laneforge.Agents.IntegrationTests.Codex;

public sealed class CodexDaemonSessionTests : IAsyncDisposable
{
    private readonly CodexHarness _harness = new(useDaemon: true);
    private FakeCodexDaemon? _daemon;

    [Fact]
    public async Task Start_and_send_use_the_daemon()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        _daemon = FakeCodexDaemon.Start(_harness.Home);
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("hello daemon", []), cancellationToken);
        var seen = await events.UntilAsync(agentEvent => agentEvent is StatusChanged { Status: AgentStatus.Idle }, cancellationToken);

        session.ExternalSessionId.Should().StartWith("daemon-thread-");
        seen.OfType<TextReceived>().Should().ContainSingle().Which.Text.Should().Be("echo: hello daemon");
        _daemon.Requests.Should().Contain(["account/read", "thread/start", "turn/start"]);
    }

    [Fact]
    public async Task Missing_daemon_socket_falls_back_to_stdio()
    {
        FakeCodexDaemonFiles.WriteStatus(_harness.Home,
            """{"status":"running","cliVersion":"0.177.1","appServerVersion":"0.177.1","socketPath":"/missing/laneforge.sock"}""");

        await AssertStdioFallbackAsync();
    }

    [Fact]
    public async Task Outdated_daemon_falls_back_to_stdio()
    {
        _daemon = FakeCodexDaemon.Start(_harness.Home, appServerVersion: "0.176.0");

        await AssertStdioFallbackAsync();
    }

    [Fact]
    public async Task Signed_out_daemon_falls_back_to_stdio()
    {
        _daemon = FakeCodexDaemon.Start(_harness.Home, signedIn: false);

        await AssertStdioFallbackAsync();
    }

    [Fact]
    public async Task Hook_restricted_daemon_falls_back_to_stdio()
    {
        _daemon = FakeCodexDaemon.Start(_harness.Home, hooksExecutable: false);

        await AssertStdioFallbackAsync();
    }

    [Fact]
    public async Task Daemon_only_without_a_usable_daemon_is_unavailable()
    {
        var message = new QueuedMessage(Guid.NewGuid(), "hello", [], DateTimeOffset.UtcNow);

        var act = () => _harness.Agent.LiveSessions.DeliverAsync("external-1", message, _harness.Settings, TestContext.Current.CancellationToken);

        var exception = await act.Should().ThrowAsync<AgentLiveUnavailableException>();
        exception.Which.Message.Should().Contain("codex app-server daemon restart");
    }

    [Fact]
    public async Task Attach_reads_an_external_thread_and_stop_unsubscribes_without_unloading_it()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        _daemon = FakeCodexDaemon.Start(_harness.Home);
        _daemon.LoadThread("external-2");
        await using var session = await _harness.Agent.LiveSessions.AttachAsync("external-2", _harness.Options(), cancellationToken);
        var events = new SessionEvents(session, cancellationToken);

        await session.SendAsync(new AgentPrompt("attached", []), cancellationToken);
        var seen = await events.UntilAsync(agentEvent => agentEvent is StatusChanged { Status: AgentStatus.Idle }, cancellationToken);
        await session.StopAsync(cancellationToken);

        session.ExternalSessionId.Should().Be("external-2");
        seen.OfType<TextReceived>().Should().ContainSingle().Which.Text.Should().Be("echo: attached");
        _daemon.Requests.Should().Contain("thread/unsubscribe");
        _daemon.LoadedThreads.Should().Contain("external-2");
    }

    [Fact]
    public async Task Deliver_starts_a_turn_with_native_images_and_unsubscribes()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        _daemon = FakeCodexDaemon.Start(_harness.Home);
        _daemon.LoadThread("external-3");
        var image = new AgentAttachment(Guid.NewGuid(), "shot.png", "/tmp/shot.png", "image/png", 100);
        var message = new QueuedMessage(Guid.NewGuid(), "delivered", [image], DateTimeOffset.UtcNow);

        await _harness.Agent.LiveSessions.DeliverAsync("external-3", message, _harness.Settings, cancellationToken);

        _daemon.Turns.Should().ContainSingle().Which.Should().Be(new FakeCodexDaemonTurn("external-3", "delivered", 1));
        _daemon.Requests.Should().Contain(["thread/resume", "turn/start", "thread/unsubscribe"]);
    }

    [Fact]
    public async Task Deliver_uses_codex_queue_when_a_turn_is_active()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        _daemon = FakeCodexDaemon.Start(_harness.Home);
        _daemon.LoadThread("external-4");
        _daemon.MarkTurnActive("external-4");
        var message = new QueuedMessage(Guid.NewGuid(), "queued", [], DateTimeOffset.UtcNow);

        await _harness.Agent.LiveSessions.DeliverAsync("external-4", message, _harness.Settings, cancellationToken);

        FakeCodexDaemonFiles.ReadQueue(_harness.Home).Should().Contain("external-4\tqueued");
    }

    [Fact]
    public async Task Laneforge_never_restarts_the_daemon()
    {
        FakeCodexDaemonFiles.WriteStatus(_harness.Home,
            """{"status":"running","cliVersion":"0.177.1","appServerVersion":"0.177.1","socketPath":"/missing/laneforge.sock"}""");

        await AssertStdioFallbackAsync();

        FakeCodexDaemonFiles.ReadCommands(_harness.Home).Should().NotContain("restart");
    }

    public async ValueTask DisposeAsync()
    {
        if (_daemon is not null)
        {
            await _daemon.DisposeAsync();
        }

        _harness.Dispose();
    }

    private async Task AssertStdioFallbackAsync()
    {
        await using var session = await _harness.Agent.Sessions.StartAsync(_harness.Options(), TestContext.Current.CancellationToken);

        session.ExternalSessionId.Should().StartWith("fake-thread-");
    }
}
