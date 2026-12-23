using Laneforge.Agents.Models.Identity;
using Laneforge.Agents.Models.UsageLimits;

namespace Laneforge.App.Costs.UsageLimits;

internal sealed record UsageLimitPush(AgentId AgentId, UsageLimitReading Update);
