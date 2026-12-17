using Laneforge.Contracts.Common;

namespace Laneforge.Contracts.AgentCatalog.Models;

public sealed record AgentReadinessWarningContract(AgentReadinessWarningKindContract Kind, DisplayTextContract Message);
