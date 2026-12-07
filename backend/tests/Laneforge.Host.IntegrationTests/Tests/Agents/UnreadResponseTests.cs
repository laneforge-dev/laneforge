namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class UnreadResponseTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task CompletedTurn_Should_MarkLatestResponseUnread_When_ManagedTurnEnds()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await AgentApi.StartAsync(server.Client, registered.Id, "unread", "hello", Token);

        var session = await AgentApi.WaitForResponseStateAsync(server.Client, started.Id, AgentApi.IsUnread, Token);
        var events = await AgentApi.GetEventsAsync(server.Client, started.Id, Token);

        session.LastResponseSequence.Should().Be(
            events.Last(agentEvent => agentEvent.Kind == AgentEventKindContract.Text && agentEvent.Text == "echo: hello").Sequence);
        session.ReviewedSequence.Should().BeNull();
    }

    [Fact]
    public async Task MarkRead_Should_ReviewLatestResponseIdempotently_When_ResponseIsUnread()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await AgentApi.StartAsync(server.Client, registered.Id, "read", "hello", Token);
        var unread = await AgentApi.WaitForResponseStateAsync(server.Client, started.Id, AgentApi.IsUnread, Token);

        var read = await AgentApi.MarkReadAsync(server.Client, started.Id, Token);
        var again = await AgentApi.MarkReadAsync(server.Client, started.Id, Token);

        read.ReviewedSequence.Should().Be(unread.LastResponseSequence);
        AgentApi.IsUnread(read).Should().BeFalse();
        again.Revision.Should().Be(read.Revision);
    }

    [Fact]
    public async Task CompletedTurn_Should_MarkNewerResponseUnread_When_OlderResponseWasRead()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await AgentApi.StartAsync(server.Client, registered.Id, "newer", "hello", Token);
        var first = await AgentApi.WaitForResponseStateAsync(server.Client, started.Id, AgentApi.IsUnread, Token);
        await AgentApi.MarkReadAsync(server.Client, started.Id, Token);

        using var sent = await AgentApi.PostMessageAsync(server.Client, started.Id, "again", Token);
        var second = await AgentApi.WaitForResponseStateAsync(
            server.Client,
            started.Id,
            session => session.LastResponseSequence > first.LastResponseSequence,
            Token);

        AgentApi.IsUnread(second).Should().BeTrue();
        second.ReviewedSequence.Should().Be(first.LastResponseSequence);
    }

    [Fact]
    public async Task SendMessage_Should_MarkResponseRead_When_UserContinuesTheConversation()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var started = await AgentApi.StartAsync(server.Client, registered.Id, "continue", "hello", Token);
        var first = await AgentApi.WaitForResponseStateAsync(server.Client, started.Id, AgentApi.IsUnread, Token);

        using var sent = await AgentApi.PostMessageAsync(server.Client, started.Id, "again", Token);
        var continued = await AgentApi.WaitForResponseStateAsync(
            server.Client,
            started.Id,
            session => session.ReviewedSequence == first.LastResponseSequence,
            Token);

        continued.ReviewedSequence.Should().Be(first.LastResponseSequence);
    }

    [Fact]
    public async Task UnreadResponse_Should_SurviveRestart_When_HostStartsAgain()
    {
        using var repository = GitTestRepository.Create();
        var databaseFolder = Path.Combine(Path.GetTempPath(), "laneforge-tests", Guid.NewGuid().ToString("N"));
        Dictionary<string, string?> settings = new(StringComparer.Ordinal)
        {
            ["StoreOptions:DatabasePath"] = Path.Combine(databaseFolder, "laneforge.db")
        };
        try
        {
            AgentSessionContract unread;
            await using (var first = await HostTestServer.StartAsync(settings, Token))
            {
                var registered = await HostApi.RegisterAsync(first.Client, repository.Path, Token);
                var started = await AgentApi.StartAsync(first.Client, registered.Id, "restart", "hello", Token);
                unread = await AgentApi.WaitForResponseStateAsync(first.Client, started.Id, AgentApi.IsUnread, Token);
            }

            await using var second = await HostTestServer.StartAsync(settings, Token);
            var restored = await AgentApi.GetSessionAsync(second.Client, unread.Id, Token);

            restored.LastResponseSequence.Should().Be(unread.LastResponseSequence);
            AgentApi.IsUnread(restored).Should().BeTrue();
        }
        finally
        {
            if (Directory.Exists(databaseFolder))
            {
                Directory.Delete(databaseFolder, recursive: true);
            }
        }
    }

    [Fact]
    public async Task MarkRead_Should_ReturnNotFound_When_AgentIsUnknown()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await AgentApi.PostReadAsync(server.Client, Guid.NewGuid(), Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
