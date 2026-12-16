using Laneforge.Contracts.Common;

namespace Laneforge.Contracts.AgentCatalog.Models;

public sealed record GitToolContract(GitReadinessContract Readiness, string? ExecutablePath, string? Version, string MinimumVersion, DisplayTextContract Message);
