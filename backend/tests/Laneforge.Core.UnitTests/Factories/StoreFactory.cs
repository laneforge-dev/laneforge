namespace Laneforge.Core.UnitTests.Factories;

internal static class StoreFactory
{
    private static readonly DateTimeOffset BaseTime = new(2026, 11, 22, 10, 0, 0, TimeSpan.Zero);

    public static DateTimeOffset At(int minutes) => BaseTime.AddMinutes(minutes);

    public static StoredRepository NewRepository(string path, string name = "repo", int minutes = 0) =>
        new(Guid.NewGuid(), path, name, "main", At(minutes));

    public static StoredLane NewLane(Guid repositoryId, string name, int minutes = 0) =>
        new(Guid.NewGuid(), repositoryId, name, $"lane/{name}", $"/tmp/worktrees/{name}", At(minutes));

    public static AgentSession NewSession(
        Guid? repositoryId = null,
        Guid? laneId = null,
        string? externalSessionId = null,
        int minutes = 0) =>
        new(
            Guid.NewGuid(),
            AgentSessionKind.Managed,
            AgentVendor.ClaudeCode,
            repositoryId,
            laneId,
            externalSessionId,
            "/tmp/cwd",
            null,
            AgentSessionStatus.Starting,
            null,
            null,
            At(minutes),
            At(minutes));

    public static AgentEventRecord NewEvent(Guid sessionId, string kind, string payload = "{}", int minutes = 0) =>
        new(0, sessionId, 0, kind, payload, At(minutes));
}
