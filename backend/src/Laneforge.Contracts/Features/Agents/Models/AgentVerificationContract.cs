namespace Laneforge.Contracts.Features.Agents.Models;

public sealed record AgentVerificationContract(string Command, bool Passed, DateTimeOffset FinishedAt);
