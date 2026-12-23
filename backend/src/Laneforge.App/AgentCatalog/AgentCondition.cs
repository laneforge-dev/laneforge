using Laneforge.Agents.Models.Hooks;
using Laneforge.Agents.Models.Installation;

namespace Laneforge.App.AgentCatalog;

internal sealed record AgentCondition(AgentReadiness Readiness, AgentHookInstallState Hooks);
