namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class ObservedUnreadResponseTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ClaudeLog_Should_MarkResponseUnread_When_AssistantEndsTheTurn()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, "Fix it"), Token);
        var created = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);

        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeAssistant(sessionId, cwd, "Working on it"), Token);
        await AgentApi.WaitForEventsAsync(server.Client, created.Id, list => list.Count == 2, Token);
        var running = await AgentApi.GetSessionAsync(server.Client, created.Id, Token);
        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeFinalAssistant(sessionId, cwd, "Fixed"), Token);
        var unread = await AgentApi.WaitForResponseStateAsync(server.Client, created.Id, AgentApi.IsUnread, Token);
        var events = await AgentApi.GetEventsAsync(server.Client, created.Id, Token);

        running.LastResponseSequence.Should().BeNull();
        unread.LastResponseSequence.Should().Be(events.Single(agentEvent => agentEvent.Text == "Fixed").Sequence);
    }

    [Fact]
    public async Task ClaudeLog_Should_MarkResponseRead_When_UserPromptsInTheTerminal()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await File.WriteAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, "Fix it"), Token);
        var created = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == sessionId, Token);
        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeFinalAssistant(sessionId, cwd, "Fixed"), Token);
        var unread = await AgentApi.WaitForResponseStateAsync(server.Client, created.Id, AgentApi.IsUnread, Token);

        await File.AppendAllTextAsync(log, ObservedLogs.ClaudeUser(sessionId, cwd, "Thanks, now test it"), Token);
        var read = await AgentApi.WaitForResponseStateAsync(server.Client, created.Id, session => !AgentApi.IsUnread(session), Token);

        read.ReviewedSequence.Should().Be(unread.LastResponseSequence);
    }

    [Fact]
    public async Task CodexRollout_Should_MarkResponseUnread_When_TaskCompletes()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var threadId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var rollout = ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, threadId);
        await File.WriteAllTextAsync(
            rollout,
            ObservedLogs.CodexMeta(threadId, cwd) + ObservedLogs.CodexMessage("user", "Add a README"),
            Token);
        var created = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == threadId, Token);

        await File.AppendAllTextAsync(
            rollout,
            ObservedLogs.CodexMessage("assistant", "Added the README.") + ObservedLogs.CodexTaskComplete(),
            Token);
        var unread = await AgentApi.WaitForResponseStateAsync(server.Client, created.Id, AgentApi.IsUnread, Token);
        var events = await AgentApi.GetEventsAsync(server.Client, created.Id, Token);

        unread.LastResponseSequence.Should().Be(events.Single(agentEvent => agentEvent.Text == "Added the README.").Sequence);
    }

    [Fact]
    public async Task ObservedImport_Should_TreatResponseAsRead_When_LogIsOld()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = await server.ObservedWorkspaceAsync(Token);
        var log = ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId);
        await ObservedLogs.WriteOldLogAsync(
            log,
            ObservedLogs.ClaudeUser(sessionId, cwd, "Old task") + ObservedLogs.ClaudeFinalAssistant(sessionId, cwd, "Old answer"),
            TimeSpan.FromMinutes(30),
            Token);

        var created = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == sessionId && candidate.LastResponseSequence is not null,
            Token);

        AgentApi.IsUnread(created).Should().BeFalse();
        created.ReviewedSequence.Should().Be(created.LastResponseSequence);
    }
}
