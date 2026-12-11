namespace Laneforge.Host.IntegrationTests.Tests.Agents;

public sealed class AgentArchiveTests
{
    private static CancellationToken Token => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ArchiveAgent_Should_RejectThenArchiveAndUnarchive_When_ManagedAgentIsLiveThenStopped()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        var registered = await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        var session = await AgentApi.StartAsync(server.Client, registered.Id, "archived", "hello", Token);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => AgentApi.IdleCount(list) == 1, Token);

        using var rejected = await server.Client.PostAsync(AgentApi.Route(ApiRoutes.Agents.Archive, session.Id), null, Token);
        await AgentApi.StopAsync(server.Client, session.Id, Token);
        var archived = await PostAsync(server.Client, ApiRoutes.Agents.Archive, session.Id);
        var listed = await AgentApi.GetSessionAsync(server.Client, session.Id, Token);
        var restored = await PostAsync(server.Client, ApiRoutes.Agents.Unarchive, session.Id);

        rejected.StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await ProblemResponse.ReadAsync(rejected, Token)).ErrorCode.Should().Be(ErrorCodes.AgentArchiveActive);
        archived.ArchivedAt.Should().NotBeNull();
        listed.ArchivedAt.Should().Be(archived.ArchivedAt);
        restored.ArchivedAt.Should().BeNull();
    }

    [Fact]
    public async Task ArchiveAgent_Should_ReturnNotFound_When_AgentDoesNotExist()
    {
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);

        using var response = await server.Client.PostAsync(AgentApi.Route(ApiRoutes.Agents.Archive, Guid.NewGuid()), null, Token);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAgents_Should_ReportLastVerification_When_ObservedAgentRunsTests()
    {
        using var repository = GitTestRepository.Create();
        await using var server = await HostTestServer.StartAsync(cancellationToken: Token);
        await HostApi.RegisterAsync(server.Client, repository.Path, Token);
        await HostApi.SetDiscoveryAsync(server.Client, true, Token);
        var sessionId = Guid.NewGuid().ToString();
        var cwd = repository.Path;

        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, sessionId),
            ObservedLogs.ClaudeUser(sessionId, cwd, "Run the tests")
            + ObservedLogs.ClaudeBash(sessionId, cwd, "tool-1", "rtk dotnet build")
            + ObservedLogs.ClaudeToolResult(sessionId, cwd, "tool-1", false)
            + ObservedLogs.ClaudeBash(sessionId, cwd, "tool-2", "git status")
            + ObservedLogs.ClaudeToolResult(sessionId, cwd, "tool-2", false)
            + ObservedLogs.ClaudeBash(sessionId, cwd, "tool-3", "pnpm test")
            + ObservedLogs.ClaudeToolResult(sessionId, cwd, "tool-3", true),
            Token);
        var session = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.ExternalSessionId == sessionId && candidate.LastVerification is not null,
            Token);

        session.LastVerification!.Command.Should().Be("pnpm test");
        session.LastVerification.Passed.Should().BeFalse();
    }

    private static async Task<AgentSessionContract> PostAsync(HttpClient client, string route, Guid agentId)
    {
        using var response = await client.PostAsync(AgentApi.Route(route, agentId), null, Token);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        return (await response.Content.ReadFromJsonAsync(LaneforgeJsonContext.Default.AgentSessionContract, Token))!;
    }
}
