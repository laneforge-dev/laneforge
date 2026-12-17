namespace Laneforge.Contracts.Sessions.Models;

public sealed record AgentVerificationContract(string Command, bool Passed, DateTimeOffset FinishedAt);
