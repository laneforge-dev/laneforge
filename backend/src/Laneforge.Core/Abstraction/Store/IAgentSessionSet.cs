namespace Laneforge.Core.Abstraction.Store;

internal interface IAgentSessionSet : IStoreSet<AgentSession>
{
    void SetArchivedAt(Guid sessionId, DateTimeOffset? archivedAt);

    void IncrementRevision(Guid sessionId);

    void SetLastVerification(Guid sessionId, string command, bool passed, DateTimeOffset finishedAt);
}
