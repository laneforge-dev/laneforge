namespace Laneforge.Contracts.Sessions.Models;

public sealed record SessionImportSkipContract(string AgentId, string ExternalSessionId, SessionImportSkipReasonContract Reason);
