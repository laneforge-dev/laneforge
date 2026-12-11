namespace Laneforge.Host.IntegrationTests.Infrastructure;

internal static class ObservedSessionApi
{
    public static async Task<(string ExternalId, AgentSessionContract Session)> CreateClaudeAsync(
        HostTestServer server,
        string cwd,
        string? externalId,
        CancellationToken cancellationToken)
    {
        externalId ??= Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.ClaudeLogPath(server.ClaudeProjectsPath, cwd, externalId),
            ObservedLogs.ClaudeUser(externalId, cwd, "Look around"),
            cancellationToken);
        var session = await AgentApi.WaitForSessionAsync(server.Client, candidate => candidate.ExternalSessionId == externalId, cancellationToken);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Count == 1, cancellationToken);
        return (externalId, session);
    }

    public static async Task<(string ExternalId, AgentSessionContract Session)> CreateCodexAsync(
        HostTestServer server,
        string cwd,
        string? externalId,
        CancellationToken cancellationToken)
    {
        externalId ??= Guid.NewGuid().ToString();
        await File.WriteAllTextAsync(
            ObservedLogs.CodexRolloutPath(server.CodexSessionsPath, externalId),
            ObservedLogs.CodexMeta(externalId, cwd) + ObservedLogs.CodexMessage("user", "Look around"),
            cancellationToken);
        var session = await AgentApi.WaitForSessionAsync(
            server.Client,
            candidate => candidate.Vendor == AgentVendorContract.Codex && candidate.ExternalSessionId == externalId,
            cancellationToken);
        await AgentApi.WaitForEventsAsync(server.Client, session.Id, list => list.Count == 1, cancellationToken);
        return (externalId, session);
    }
}
