using Laneforge.Contracts.Common;

namespace Laneforge.Contracts.AgentCatalog.Models;

public sealed record AgentHookInstallContract(AgentHookInstallStatusContract Status, DisplayTextContract? Message);
